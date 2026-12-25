namespace RespondaRapido.Domain;

/// <summary>
/// Regras e estado da partida, sem rede e sem relógio próprio: quem chama informa o instante atual.
/// Não é thread-safe; <c>GameSession</c> serializa o acesso.
/// </summary>
public sealed class Match(IReadOnlyList<QuestionModule> modules, IPrizeLadder prizeLadder, IScoringPolicy scoring, IQuestionPicker picker,
    PhaseTimings initialTimings, int initialQuestionCount = 10)
{
    private const string LeaderOnly = "Só quem lidera a sala pode fazer isso.";

    private readonly Dictionary<string, Player> players = [];
    /// <summary>Perguntas que já saíram, por módulo.</summary>
    private readonly Dictionary<string, HashSet<int>> usedQuestions = modules.ToDictionary(m => m.Name, _ => new HashSet<int>());
    private readonly Dictionary<string, int> arrivals = [];
    /// <summary>Personagem de cada um. Sobrevive a quedas na sala, quando a pessoa sai da lista.</summary>
    private readonly Dictionary<string, int> seats = [];
    private QuestionModule module = modules[0];
    private HashSet<string> selectedSubjects = AllSubjects(modules[0]);
    private int questionCount = initialQuestionCount;
    private int scoredQuestions;
    private QuizQuestion? current;
    private int questionIndex = -1;
    private DateTimeOffset? phaseEndsAt;
    private PhaseTimings timings = initialTimings;

    public GamePhase Phase { get; private set; } = GamePhase.Lobby;
    public IReadOnlyCollection<Player> Players => players.Values;

    /// <summary>Quem entrou primeiro entre os conectados. Se cair, o próximo assume até a pessoa voltar.</summary>
    private Player? Leader => players.Values.Where(p => p.Connected).MinBy(p => p.Arrival);
    private bool IsLeader(string id) => Leader?.Id == id;

    private bool OptionsLocked => Phase is GamePhase.Suspense or GamePhase.Reveal or GamePhase.Ranking;
    private bool ResultVisible => Phase is GamePhase.Reveal or GamePhase.Ranking;
    private bool CanFinish => ResultVisible || (questionIndex > 0 && (Phase is GamePhase.QuestionOpen or GamePhase.Suspense));

    public string? Join(string id, string name)
    {
        if (Phase != GamePhase.Lobby) return "A partida já começou.";
        if (Add(id, name) is { } error) return error;
        ResetOrder();
        return null;
    }

    /// <summary>
    /// Volta de quem já tinha entrado, em qualquer fase: só se perde o que não deu para responder.
    /// Quem caiu ainda na sala saiu da lista e entra em último, sem saldo.
    /// </summary>
    public string? Return(string id, string name)
    {
        if (Phase == GamePhase.Lobby && !players.ContainsKey(id)) return Join(id, name);
        if (!players.TryGetValue(id, out var player)) return Add(id, name);
        players[id] = player with { Connected = true };
        return null;
    }

    private string? Add(string id, string name)
    {
        if (players.Values.Any(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))) return "Esse nome já está em uso.";
        // Volta com o personagem que tinha, se ninguém o pegou; senão, o primeiro livre da cor menos usada.
        var seat = seats.TryGetValue(id, out var previous) && IsSeatFree(previous) ? previous
            : Enumerable.Range(0, Math.Max(Player.Characters, players.Count + 1)).Where(IsSeatFree)
                .MinBy(s => (players.Values.Count(p => p.Seat % Player.Colors == s % Player.Colors), s));
        seats[id] = seat;
        if (!arrivals.TryGetValue(id, out var arrival)) arrivals[id] = arrival = arrivals.Count;
        // Quem só chega agora perdeu as perguntas anteriores: sem somar o tempo delas, ganharia o desempate.
        var missedMs = scoredQuestions * AnswerLimitMs;
        players[id] = new Player(id, name, seat) { Arrival = arrival, Position = players.Count, PreviousPosition = players.Count, TotalMs = missedMs, PreviousTotalMs = missedMs };
        return null;
    }

    private bool IsSeatFree(int seat) => players.Values.All(p => p.Seat != seat);

    public string? ChooseCharacter(string id, int seat)
    {
        if (Phase != GamePhase.Lobby) return "A partida já começou.";
        if (seat is < 0 or >= Player.Characters) return "Personagem inválido.";
        if (!players.TryGetValue(id, out var player)) return "Participante não encontrado.";
        if (player.Seat == seat) return null;
        if (!IsSeatFree(seat)) return "Alguém pegou esse personagem antes.";
        players[id] = player with { Seat = seat };
        seats[id] = seat;
        return null;
    }

    public void Leave(string id, DateTimeOffset now)
    {
        if (!players.TryGetValue(id, out var player)) return;
        if (Phase == GamePhase.Lobby) { players.Remove(id); ResetOrder(); return; }
        players[id] = player with { Connected = false };
        CloseIfEveryoneAnswered(now);
    }

    public string? Configure(string id, string moduleName, int count, IEnumerable<string> subjectCodes, PhaseTimings chosenTimings)
    {
        if (!IsLeader(id)) return LeaderOnly;
        if (Phase != GamePhase.Lobby) return "A partida já começou.";
        if (modules.FirstOrDefault(m => m.Name == moduleName) is not { } chosen) return "Módulo de perguntas desconhecido.";
        // Ao trocar de módulo, os temas recebidos ainda são os do anterior.
        selectedSubjects = chosen == module ? subjectCodes.Where(code => module.Subjects.Any(s => s.Code == code)).ToHashSet() : AllSubjects(chosen);
        module = chosen;
        questionCount = count;
        timings = chosenTimings;
        return null;
    }

    public string? Start(string id, DateTimeOffset now)
    {
        if (!IsLeader(id)) return LeaderOnly;
        if (Phase != GamePhase.Lobby) return "A partida já começou.";
        if (module.Subjects.Count > 0 && selectedSubjects.Count == 0) return "Escolha pelo menos um tema.";

        var needs = Enumerable.Range(0, Ladder.TotalQuestions).GroupBy(Ladder.GetDifficulty)
            .Select(group => (Difficulty: group.Key, Needed: group.Count())).ToArray();
        foreach (var (difficulty, needed) in needs)
        {
            var available = Candidates(difficulty, includeUsed: true).Count();
            if (available < needed) return $"Os temas escolhidos têm {available} perguntas{(difficulty is null ? "" : $" de nível {difficulty}")}, mas a partida precisa de {needed}.";
        }
        // Partidas seguidas só voltam a repetir perguntas quando as inéditas não bastam.
        if (needs.Any(n => Candidates(n.Difficulty, includeUsed: false).Count() < n.Needed)) usedQuestions[module.Name].Clear();

        questionIndex = 0;
        Enter(GamePhase.Countdown, now + Seconds(timings.CountdownSeconds));
        return null;
    }

    public string? Answer(string id, int option, DateTimeOffset now)
    {
        if (Phase != GamePhase.QuestionOpen || now >= phaseEndsAt) return "O tempo para responder acabou.";
        if (option is < 0 or > 3) return "Alternativa inválida.";
        if (!players.TryGetValue(id, out var player)) return "Participante não encontrado.";
        if (player.Answered) return "Sua resposta já foi registrada.";
        // Em décimos, como aparece na tela: tempos que se leem iguais são empate.
        var answerMs = AnswerLimitMs - (int)(phaseEndsAt!.Value - now).TotalMilliseconds;
        players[id] = player with { SelectedOption = option, AnswerMs = (int)Math.Round(answerMs / 100.0) * 100 };
        CloseIfEveryoneAnswered(now);
        return null;
    }

    /// <summary>Quem lidera pode encurtar a revelação e o placar.</summary>
    public string? Skip(string id, DateTimeOffset now)
    {
        if (!IsLeader(id)) return LeaderOnly;
        if (Phase is not (GamePhase.Reveal or GamePhase.Ranking)) return "Ainda não é hora de avançar.";
        Advance(now);
        return null;
    }

    /// <summary>Volta à sala, de qualquer fase, com quem continua conectado e saldos zerados.</summary>
    public string? Restart(string id)
    {
        if (!IsLeader(id)) return LeaderOnly;
        if (Phase == GamePhase.Lobby) return null; // Toque repetido: já está na sala.
        foreach (var player in players.Values.ToArray())
        {
            if (player.Connected) players[player.Id] = new Player(player.Id, player.Name, player.Seat) { Arrival = player.Arrival };
            else players.Remove(player.Id);
        }
        ResetOrder();
        questionIndex = -1;
        scoredQuestions = 0;
        current = null;
        Enter(GamePhase.Lobby, null);
        return null;
    }

    /// <summary>Encerra antes da hora, com a pontuação até aqui. Pergunta ainda sem resultado não conta.</summary>
    public string? Finish(string id)
    {
        if (!IsLeader(id)) return LeaderOnly;
        if (!CanFinish) return "Ainda não há resultado para mostrar.";
        current = null;
        Enter(GamePhase.Finished, null);
        return null;
    }

    /// <summary>Avança as fases com prazo vencido. Retorna se algo mudou.</summary>
    public bool Tick(DateTimeOffset now)
    {
        if (phaseEndsAt is null || now < phaseEndsAt) return false;
        // Sem ninguém conectado, o placar espera alguém voltar em vez de gastar as perguntas.
        if (Phase == GamePhase.Ranking && !players.Values.Any(p => p.Connected)) return false;
        Advance(now);
        return true;
    }

    private void Advance(DateTimeOffset now)
    {
        switch (Phase)
        {
            case GamePhase.Countdown: OpenQuestion(now); break;
            case GamePhase.QuestionOpen: Enter(GamePhase.Suspense, now + Seconds(timings.SuspenseSeconds)); break;
            case GamePhase.Suspense: Score(); Enter(GamePhase.Reveal, now + Seconds(timings.RevealSeconds)); break;
            case GamePhase.Reveal: Enter(GamePhase.Ranking, now + Seconds(timings.RankingSeconds)); break;
            case GamePhase.Ranking when questionIndex + 1 < Ladder.TotalQuestions: questionIndex++; OpenQuestion(now); break;
            case GamePhase.Ranking: current = null; Enter(GamePhase.Finished, null); break;
        }
    }

    public HostView ViewForHost(DateTimeOffset now) => new(Phase, module.Name, module.Tiebreak,
        players.Values.OrderBy(p => p.Arrival).Select(p => new HostPlayerView(p.Id, p.Name, p.Seat, p.Connected, p.Answered,
            OptionsLocked ? p.SelectedOption : null, ResultVisible ? p.Correct : null,
            p.Balance, p.PreviousBalance, ResultVisible ? p.AnswerMs : null, p.TotalMs, p.PreviousTotalMs, p.CorrectCount, p.PreviousCorrectCount,
            p.Position, p.PreviousPosition, RankOf(p, Current), RankOf(p, Previous), HasBestTiebreak(p))).ToArray(),
        Leader?.Id, module.Subjects.Where(s => selectedSubjects.Contains(s.Code)).ToArray(), questionIndex + 1, Ladder.TotalQuestions, CurrentPrize, current?.Text, current?.Options, RemainingMs(now),
        ResultVisible ? current?.CorrectOption : null, timings.SuspenseSeconds);

    public PhoneView? ViewForPlayer(string id, DateTimeOffset now) => !players.TryGetValue(id, out var p) ? null : new(Phase, module.Tiebreak,
        questionIndex + 1, Ladder.TotalQuestions, CurrentPrize, current?.Text, current?.Options, RemainingMs(now),
        ResultVisible ? current?.CorrectOption : null, p.Name, p.Seat, p.SelectedOption, ResultVisible ? p.Correct : null,
        p.Balance, p.AnswerMs, p.TotalMs, p.CorrectCount, RankOf(p, Current), HasBestTiebreak(p), players.Count,
        IsLeader(id), CanFinish, Leader?.Name, Phase == GamePhase.Lobby && IsLeader(id) ? Settings : null,
        Phase == GamePhase.Lobby ? players.Values.Where(other => other.Id != id).Select(other => other.Seat).ToArray() : null);

    private LobbySettings Settings => new(modules.Select(m => m.Name).ToArray(), module.Name, module.Subjects, selectedSubjects.ToArray(),
        module.Tiebreak == Tiebreak.Time ? new QuestionCountRange(QuestionCount, MinQuestions, MaxQuestions) : null, timings);

    private int MaxQuestions => Math.Min(50, module.Questions.Count);
    private int MinQuestions => Math.Min(5, MaxQuestions);
    private int QuestionCount => Math.Clamp(questionCount, MinQuestions, MaxQuestions);
    private IPrizeLadder Ladder => module.Tiebreak == Tiebreak.Money ? prizeLadder : new PlainLadder(QuestionCount);
    private int AnswerLimitMs => (int)(timings.AnswerSeconds * 1000);

    private static HashSet<string> AllSubjects(QuestionModule module) => module.Subjects.Select(s => s.Code).ToHashSet();

    private IEnumerable<QuizQuestion> Candidates(char? difficulty, bool includeUsed) => module.Questions.Where(q =>
        (difficulty is null || q.Difficulty == difficulty) && (module.Subjects.Count == 0 || selectedSubjects.Contains(q.SubjectCode))
        && (includeUsed || !usedQuestions[module.Name].Contains(q.Id)));

    /// <summary>Critério da classificação: acertos primeiro; no desempate, mais dinheiro ou menos tempo.</summary>
    private (int Correct, int Tiebreak) Current(Player p) => (p.CorrectCount, module.Tiebreak == Tiebreak.Money ? p.Balance : -p.TotalMs);
    private (int Correct, int Tiebreak) Previous(Player p) => (p.PreviousCorrectCount, module.Tiebreak == Tiebreak.Money ? p.PreviousBalance : -p.PreviousTotalMs);

    /// <summary>O título ao lado de quem venceu: mais dinheiro ou menos tempo, entre quem acertou alguma.</summary>
    private bool HasBestTiebreak(Player player) => player.CorrectCount > 0
        && players.Values.Where(p => p.CorrectCount > 0).All(other => Current(other).Tiebreak <= Current(player).Tiebreak);

    /// <summary>Empatados nos dois critérios dividem a colocação, e a seguinte é pulada: 1, 2, 2, 4.</summary>
    private int RankOf(Player player, Func<Player, (int Correct, int Tiebreak)> standing) =>
        players.Values.Count(other => standing(other).CompareTo(standing(player)) > 0) + 1;

    private static TimeSpan Seconds(double value) => TimeSpan.FromSeconds(value);

    private int CurrentPrize => questionIndex < 0 ? 0 : Ladder.GetPrize(questionIndex);

    private int? RemainingMs(DateTimeOffset now) => Phase is GamePhase.Countdown or GamePhase.QuestionOpen or GamePhase.Ranking && phaseEndsAt is { } end
        ? (int)Math.Max(0, (end - now).TotalMilliseconds) : null;

    private void Enter(GamePhase phase, DateTimeOffset? endsAt) { Phase = phase; phaseEndsAt = endsAt; }

    private void OpenQuestion(DateTimeOffset now)
    {
        current = picker.Pick(Candidates(Ladder.GetDifficulty(questionIndex), includeUsed: false).ToArray());
        usedQuestions[module.Name].Add(current.Id);
        foreach (var player in players.Values.ToArray()) players[player.Id] = player with { SelectedOption = null, Correct = null, AnswerMs = null };
        Enter(GamePhase.QuestionOpen, now + Seconds(timings.AnswerSeconds));
    }

    /// <summary>Quem caiu não segura a partida; sem ninguém conectado, vale o prazo normal.</summary>
    private void CloseIfEveryoneAnswered(DateTimeOffset now)
    {
        if (Phase != GamePhase.QuestionOpen) return;
        var connected = players.Values.Where(p => p.Connected).ToArray();
        if (connected.Length > 0 && connected.All(p => p.Answered)) Advance(now);
    }

    private void Score()
    {
        var prize = Ladder.GetPrize(questionIndex);
        scoredQuestions++;
        var scored = players.Values.Select(p =>
        {
            var correct = p.SelectedOption == current!.CorrectOption;
            return p with { Correct = correct, PreviousBalance = p.Balance, Balance = scoring.Apply(p.Balance, correct, prize),
                PreviousTotalMs = p.TotalMs, TotalMs = p.TotalMs + (p.AnswerMs ?? AnswerLimitMs),
                PreviousCorrectCount = p.CorrectCount, CorrectCount = p.CorrectCount + (correct ? 1 : 0) };
        });
        // Em empate, quem já estava na frente continua na frente: ninguém se move sem motivo.
        var ordered = scored.OrderByDescending(Current).ThenBy(p => p.Position).ToArray();
        for (var i = 0; i < ordered.Length; i++)
            players[ordered[i].Id] = ordered[i] with { PreviousPosition = ordered[i].Position, Position = i };
    }

    private void ResetOrder()
    {
        var ordered = players.Values.OrderBy(p => p.Arrival).ToArray();
        for (var i = 0; i < ordered.Length; i++) players[ordered[i].Id] = ordered[i] with { Position = i, PreviousPosition = i };
    }
}
