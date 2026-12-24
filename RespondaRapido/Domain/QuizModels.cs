namespace RespondaRapido.Domain;

public sealed record QuizQuestion(int Id, int Number, string Text, string[] Options, int CorrectOption, char Difficulty, string SubjectCode);
public sealed record Subject(string Code, string Name);

/// <summary>
/// Lobby → QuestionOpen → Suspense → Reveal → Ranking → (próxima pergunta ou Finished).
/// Da primeira pergunta ao final tudo avança sozinho; o anfitrião pode encurtar Reveal e Ranking.
/// </summary>
public enum GamePhase { Lobby, QuestionOpen, Suspense, Reveal, Ranking, Finished }

public sealed record Player(string Id, string Name, int Seat)
{
    public bool Connected { get; init; } = true;
    public int? SelectedOption { get; init; }
    public bool? Correct { get; init; }
    public int Balance { get; init; }
    public int PreviousBalance { get; init; }
    public int CorrectCount { get; init; }
    public int PreviousCorrectCount { get; init; }
    /// <summary>Linha que ocupa no placar (0 = topo). Nunca se repete; a colocação, que admite empate, é calculada em <see cref="Match"/>.</summary>
    public int Position { get; init; }
    public int PreviousPosition { get; init; }
    public bool Answered => SelectedOption is not null;
}

public sealed record HostPlayerView(string Id, string Name, int Seat, bool Connected, bool Answered, int? SelectedOption, bool? Correct,
    int Balance, int PreviousBalance, int CorrectCount, int PreviousCorrectCount,
    int Position, int PreviousPosition, int Rank, int PreviousRank);

public sealed record HostView(GamePhase Phase, IReadOnlyList<HostPlayerView> Players, IReadOnlyList<Subject> Subjects,
    int QuestionNumber, int TotalQuestions, int Prize, string? Question, string[]? Options, int? RemainingMs, int? CorrectOption, PhaseTimings Timings);

/// <summary>O celular recebe apenas os dados do próprio jogador.</summary>
public sealed record PhoneView(GamePhase Phase, int QuestionNumber, int TotalQuestions, int Prize, string? Question, string[]? Options,
    int? RemainingMs, int? CorrectOption, string Name, int Seat, int? SelectedOption, bool? Correct, int Balance, int CorrectCount, int Rank,
    bool HasMostMoney, int PlayerCount);

public sealed class QuizSettings
{
    public const string SectionName = "Quiz";
    public int AnswerSeconds { get; set; } = 20;
    public double SuspenseSeconds { get; set; } = 5;
    public double RevealSeconds { get; set; } = 6;
    public double RankingSeconds { get; set; } = 8;
    /// <summary>Quanto tempo um celular pode ficar mudo antes de a partida deixar de esperar por ele.</summary>
    public double DisconnectSeconds { get; set; } = 12;
    public string QuestionsFile { get; set; } = "perguntas.csv";
    public int LobbyNameMinLength { get; set; } = 2;
    public int LobbyNameMaxLength { get; set; } = 24;
    public bool OpenBrowserOnStart { get; set; } = true;
    public string BrowserUrl { get; set; } = "http://localhost:5078/";
    /// <summary>IP ou nome mostrado no link dos celulares. Vazio = detectar o endereço da rede local.</summary>
    public string JoinHost { get; set; } = "";
}

/// <summary>Duração das fases, em segundos. Sempre dentro dos limites, venha do arquivo ou da tela do anfitrião.</summary>
public sealed record PhaseTimings
{
    public double AnswerSeconds { get; }
    public double SuspenseSeconds { get; }
    public double RevealSeconds { get; }
    public double RankingSeconds { get; }

    public PhaseTimings(double answerSeconds, double suspenseSeconds, double revealSeconds, double rankingSeconds)
    {
        AnswerSeconds = Math.Clamp(answerSeconds, 5, 180);
        SuspenseSeconds = Math.Clamp(suspenseSeconds, 0, 30);
        RevealSeconds = Math.Clamp(revealSeconds, 1, 60);
        // Menos que isso cortaria a animação das trocas de posição.
        RankingSeconds = Math.Clamp(rankingSeconds, 5, 60);
    }
}
