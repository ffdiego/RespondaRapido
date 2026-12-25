namespace RespondaRapido.Domain;

/// <summary>Quantas perguntas a partida tem, quanto vale cada uma e de que dificuldade ela é.</summary>
public interface IPrizeLadder
{
    int TotalQuestions { get; }
    int GetPrize(int questionIndex);
    /// <summary>Nulo quando qualquer dificuldade serve.</summary>
    char? GetDifficulty(int questionIndex);
}

public sealed class PrizeLadder : IPrizeLadder
{
    private static readonly int[] Prizes = [1000, 2000, 3000, 4000, 5000, 10000, 20000, 30000, 40000, 50000, 100000, 200000, 300000, 400000, 500000, 1000000];
    public int TotalQuestions => Prizes.Length;
    public int GetPrize(int index) => Prizes[index];
    public char? GetDifficulty(int index) => index < 5 ? 'A' : index < 10 ? 'B' : index < 15 ? 'C' : 'D';
}

/// <summary>Perguntas sem valor nem dificuldade, na quantidade que quem lidera escolher.</summary>
public sealed record PlainLadder(int TotalQuestions) : IPrizeLadder
{
    public int GetPrize(int questionIndex) => 0;
    public char? GetDifficulty(int questionIndex) => null;
}

public interface IScoringPolicy { int Apply(int currentBalance, bool correct, int prize); }

public sealed class CorrectAnswerScoringPolicy : IScoringPolicy
{
    public int Apply(int currentBalance, bool correct, int prize) => correct ? currentBalance + prize : currentBalance;
}

public interface IQuestionPicker { QuizQuestion Pick(IReadOnlyList<QuizQuestion> candidates); }

public sealed class RandomQuestionPicker : IQuestionPicker
{
    public QuizQuestion Pick(IReadOnlyList<QuizQuestion> candidates) => candidates[Random.Shared.Next(candidates.Count)];
}
