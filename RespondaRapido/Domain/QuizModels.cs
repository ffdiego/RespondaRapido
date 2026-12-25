namespace RespondaRapido.Domain;

public sealed record QuizQuestion(int Id, string Text, string[] Options, int CorrectOption, char? Difficulty, string SubjectCode);
public sealed record Subject(string Code, string Name);

/// <summary>O que separa quem tem a mesma quantidade de acertos: mais dinheiro ou menos tempo somado para responder.</summary>
public enum Tiebreak { Money, Time }

/// <summary>Um conjunto de perguntas e as regras que valem para ele. <c>Subjects</c> vazio = perguntas sem tema.</summary>
public sealed record QuestionModule(string Name, Tiebreak Tiebreak, IReadOnlyList<QuizQuestion> Questions, IReadOnlyList<Subject> Subjects);

/// <summary>
/// Lobby → Countdown → QuestionOpen → Suspense → Reveal → Ranking → (próxima pergunta ou Finished).
/// Depois de iniciada, tudo avança sozinho até o final; quem lidera a sala pode encurtar Reveal e Ranking.
/// </summary>
public enum GamePhase { Lobby, Countdown, QuestionOpen, Suspense, Reveal, Ranking, Finished }

/// <param name="Seat">Personagem: uma combinação de forma e cor. A cor é o resto da divisão por <see cref="Colors"/>; a forma, só as telas conhecem.</param>
public sealed record Player(string Id, string Name, int Seat)
{
    public const int Colors = 12;
    public const int Characters = Colors * 12;
    /// <summary>Ordem de chegada. Sobrevive a quedas, para que quem entrou primeiro recupere a liderança ao voltar.</summary>
    public int Arrival { get; init; }
    public bool Connected { get; init; } = true;
    public int? SelectedOption { get; init; }
    public bool? Correct { get; init; }
    public int Balance { get; init; }
    public int PreviousBalance { get; init; }
    /// <summary>Quanto demorou nesta pergunta.</summary>
    public int? AnswerMs { get; init; }
    /// <summary>Soma do tempo de todas as perguntas; sem resposta, conta o prazo inteiro.</summary>
    public int TotalMs { get; init; }
    public int PreviousTotalMs { get; init; }
    public int CorrectCount { get; init; }
    public int PreviousCorrectCount { get; init; }
    /// <summary>Linha que ocupa no placar (0 = topo). Nunca se repete; a colocação, que admite empate, é calculada em <see cref="Match"/>.</summary>
    public int Position { get; init; }
    public int PreviousPosition { get; init; }
    public bool Answered => SelectedOption is not null;
}

public sealed record HostPlayerView(string Id, string Name, int Seat, bool Connected, bool Answered, int? SelectedOption, bool? Correct,
    int Balance, int PreviousBalance, int? AnswerMs, int TotalMs, int PreviousTotalMs, int CorrectCount, int PreviousCorrectCount,
    int Position, int PreviousPosition, int Rank, int PreviousRank, bool BestTiebreak);

public sealed record HostView(GamePhase Phase, string Module, Tiebreak Tiebreak, IReadOnlyList<HostPlayerView> Players, string? LeaderId, IReadOnlyList<Subject> SelectedSubjects,
    int QuestionNumber, int TotalQuestions, int Prize, string? Question, string[]? Options, int? RemainingMs, int? CorrectOption, double SuspenseSeconds);

/// <summary>O que quem lidera pode ajustar na sala.</summary>
public sealed record LobbySettings(IReadOnlyList<string> Modules, string Module, IReadOnlyList<Subject> Subjects, IReadOnlyCollection<string> SelectedSubjects,
    QuestionCountRange? QuestionCount, PhaseTimings Timings);

/// <summary>Quantidade de perguntas, nos módulos que deixam escolher.</summary>
public sealed record QuestionCountRange(int Value, int Min, int Max);

/// <summary>O celular recebe apenas os dados do próprio jogador.</summary>
public sealed record PhoneView(GamePhase Phase, Tiebreak Tiebreak, int QuestionNumber, int TotalQuestions, int Prize, string? Question, string[]? Options,
    int? RemainingMs, int? CorrectOption, string Name, int Seat, int? SelectedOption, bool? Correct, int Balance, int? AnswerMs, int TotalMs, int CorrectCount, int Rank,
    bool BestTiebreak, int PlayerCount, bool IsLeader, bool CanFinish, string? LeaderName, LobbySettings? Settings, int[]? TakenSeats);

public sealed class QuizSettings
{
    public const string SectionName = "Quiz";
    public double CountdownSeconds { get; set; } = 5;
    public int AnswerSeconds { get; set; } = 20;
    public double SuspenseSeconds { get; set; } = 5;
    public double RevealSeconds { get; set; } = 6;
    public double RankingSeconds { get; set; } = 8;
    /// <summary>Quanto tempo um celular pode ficar mudo antes de a partida deixar de esperar por ele.</summary>
    public double DisconnectSeconds { get; set; } = 12;
    /// <summary>Pasta com um CSV por módulo de perguntas.</summary>
    public string QuestionsFolder { get; set; } = "perguntas";
    /// <summary>Quantidade inicial nos módulos em que quem lidera escolhe.</summary>
    public int QuestionCount { get; set; } = 10;
    public int LobbyNameMinLength { get; set; } = 2;
    public int LobbyNameMaxLength { get; set; } = 24;
    public bool OpenBrowserOnStart { get; set; } = true;
    /// <summary>Vazio = abrir a porta em que o servidor está escutando.</summary>
    public string BrowserUrl { get; set; } = "";
    /// <summary>IP ou nome mostrado no link dos celulares. Vazio = detectar o endereço da rede local.</summary>
    public string JoinHost { get; set; } = "";
}

/// <summary>Duração das fases, em segundos. Sempre dentro dos limites, venha do arquivo ou do celular de quem lidera.</summary>
public sealed record PhaseTimings
{
    public double CountdownSeconds { get; }
    public double AnswerSeconds { get; }
    public double SuspenseSeconds { get; }
    public double RevealSeconds { get; }
    public double RankingSeconds { get; }

    public PhaseTimings(double countdownSeconds, double answerSeconds, double suspenseSeconds, double revealSeconds, double rankingSeconds)
    {
        CountdownSeconds = Math.Clamp(countdownSeconds, 3, 15);
        AnswerSeconds = Math.Clamp(answerSeconds, 5, 180);
        SuspenseSeconds = Math.Clamp(suspenseSeconds, 0, 30);
        RevealSeconds = Math.Clamp(revealSeconds, 1, 60);
        // Menos que isso cortaria a animação das trocas de posição.
        RankingSeconds = Math.Clamp(rankingSeconds, 5, 60);
    }
}
