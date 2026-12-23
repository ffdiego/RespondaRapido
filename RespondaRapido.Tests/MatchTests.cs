using RespondaRapido.Domain;

namespace RespondaRapido.Tests;

public class MatchTests
{
    private static readonly PhaseTimings Timings = new(TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(6));
    private DateTimeOffset now = DateTimeOffset.UnixEpoch;
    private readonly Match match;

    // Em todas as perguntas a alternativa certa é a 2.
    public MatchTests()
    {
        var questions = "ABCD".SelectMany(d => Enumerable.Range(0, 10).Select(_ => d))
            .Select((d, i) => new QuizQuestion(i, i, $"P{i}", ["a", "b", "c", "d"], 2, d, "V")).ToArray();
        match = new Match(questions, [new("V", "Variedades")], new PrizeLadder(), new CorrectAnswerScoringPolicy(), new RandomQuestionPicker(), Timings);
    }

    private void StartWith(params string[] names)
    {
        foreach (var name in names) Assert.Null(match.Join(name, name));
        Assert.Null(match.Start(["V"], now));
    }
    private void Wait(TimeSpan span) { now += span; match.Tick(now); }
    private void Answer(string id, int option) => Assert.Null(match.Answer(id, option, now));
    private HostPlayerView OnHost(string id) => match.ViewForHost(now).Players.Single(p => p.Id == id);

    [Fact]
    public void UltimaRespostaIniciaOSuspenseSemEsperarOPrazo()
    {
        StartWith("Ana", "Bia");
        Answer("Ana", 2);
        Assert.Equal(GamePhase.QuestionOpen, match.Phase);
        Answer("Bia", 0);
        Assert.Equal(GamePhase.Suspense, match.Phase);
    }

    [Fact]
    public void PrazoEncerradoIniciaOSuspense()
    {
        StartWith("Ana", "Bia");
        Answer("Ana", 2);
        Wait(Timings.Answer);
        Assert.Equal(GamePhase.Suspense, match.Phase);
        Assert.NotNull(match.Answer("Bia", 2, now));
    }

    [Fact]
    public void NadaRevelaOResultadoAntesDaHora()
    {
        StartWith("Ana", "Bia");
        Answer("Ana", 2);
        Assert.Null(OnHost("Ana").SelectedOption);
        Assert.True(OnHost("Ana").Answered);
        Answer("Bia", 0);

        var host = match.ViewForHost(now);
        var phone = match.ViewForPlayer("Ana", now)!;
        Assert.Null(host.CorrectOption);
        Assert.All(host.Players, p => { Assert.Null(p.Correct); Assert.Equal(0, p.Balance); });
        Assert.Null(phone.CorrectOption);
        Assert.Null(phone.Correct);
        Assert.Equal(0, phone.Balance);

        Wait(Timings.Suspense);
        Assert.Equal(2, match.ViewForHost(now).CorrectOption);
        Assert.True(OnHost("Ana").Correct);
        Assert.False(OnHost("Bia").Correct);
    }

    [Fact]
    public void PlacarInformaDeOndeEParaOndeCadaUmVai()
    {
        StartWith("Ana", "Bia", "Caio");
        Answer("Ana", 0); Answer("Bia", 1); Answer("Caio", 2);
        Wait(Timings.Suspense);
        Assert.Equal((2, 0), (OnHost("Caio").PreviousPosition, OnHost("Caio").Position));
        Assert.Equal((0, 1000), (OnHost("Caio").PreviousBalance, OnHost("Caio").Balance));
        // Empatados em zero mantêm a ordem entre si.
        Assert.Equal((0, 1), (OnHost("Ana").PreviousPosition, OnHost("Ana").Position));
        Assert.Equal((1, 2), (OnHost("Bia").PreviousPosition, OnHost("Bia").Position));
        Assert.Equal(2, match.ViewForPlayer("Bia", now)!.Rank);
    }

    [Fact]
    public void QuemCaiNaoSeguraAPergunta()
    {
        StartWith("Ana", "Bia");
        Answer("Ana", 2);
        match.Leave("Bia", now);
        Assert.Equal(GamePhase.Suspense, match.Phase);
        Assert.False(OnHost("Bia").Connected);
    }

    [Fact]
    public void SoARevelacaoEOPlacarPodemSerAvancados()
    {
        StartWith("Ana");
        Assert.NotNull(match.Advance(now));
        Answer("Ana", 2);
        Assert.NotNull(match.Advance(now));
        Wait(Timings.Suspense);
        Assert.Null(match.Advance(now));
        Assert.Equal(GamePhase.Ranking, match.Phase);
        Wait(TimeSpan.FromHours(1));
        Assert.Equal(GamePhase.Ranking, match.Phase);
        Assert.Null(match.Advance(now));
        Assert.Equal(GamePhase.QuestionOpen, match.Phase);
        Assert.False(OnHost("Ana").Answered);
    }

    [Fact]
    public void RespostaInvalidaOuRepetidaERecusada()
    {
        StartWith("Ana", "Bia");
        Assert.NotNull(match.Answer("Ana", 4, now));
        Assert.NotNull(match.Answer("Ana", -1, now));
        Answer("Ana", 1);
        Assert.NotNull(match.Answer("Ana", 2, now));
    }

    [Fact]
    public void PartidaCompletaTerminaEPodeRecomecar()
    {
        StartWith("Ana", "Bia");
        for (var i = 0; i < 16; i++)
        {
            Answer("Ana", 2); Answer("Bia", 2);
            Wait(Timings.Suspense); Wait(Timings.Reveal);
            Assert.Null(match.Advance(now));
        }
        Assert.Equal(GamePhase.Finished, match.Phase);
        Assert.Equal(2_665_000, OnHost("Ana").Balance);

        match.Leave("Bia", now);
        Assert.Null(match.Restart());
        Assert.Equal(GamePhase.Lobby, match.Phase);
        Assert.Equal(0, Assert.Single(match.Players).Balance);
        Assert.Null(match.Start(["V"], now));
    }
}
