using RespondaRapido.Domain;

namespace RespondaRapido.Tests;

public class MatchTests
{
    private static readonly PhaseTimings Timings = new(5, 20, 5, 6, 8);
    private DateTimeOffset now = DateTimeOffset.UnixEpoch;
    private readonly Match match;

    // Em todas as perguntas a alternativa certa é a 2.
    public MatchTests()
    {
        var questions = "ABCD".SelectMany(d => Enumerable.Range(0, 10).Select(_ => d))
            .Select((d, i) => new QuizQuestion(i, $"P{i}", ["a", "b", "c", "d"], 2, d, "V")).ToArray();
        var plain = Enumerable.Range(0, 12).Select(i => new QuizQuestion(i, $"T{i}", ["a", "b", "c", "d"], 2, null, "")).ToArray();
        match = new Match([new("Milhão", Tiebreak.Money, questions, [new("V", "Variedades")]), new("Trivia", Tiebreak.Time, plain, [])], new PrizeLadder(), new CorrectAnswerScoringPolicy(), new RandomQuestionPicker(), Timings);
    }

    private void StartWith(params string[] names)
    {
        foreach (var name in names) Assert.Null(match.Join(name, name));
        Assert.Null(match.Start(LeaderId, now));
        Wait(Timings.CountdownSeconds);
    }
    private string LeaderId => match.ViewForHost(now).LeaderId!;
    private string? Skip() => match.Skip(LeaderId, now);
    private void Wait(double seconds) { now += TimeSpan.FromSeconds(seconds); match.Tick(now); }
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
        Wait(Timings.AnswerSeconds);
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

        Wait(Timings.SuspenseSeconds);
        Assert.Equal(2, match.ViewForHost(now).CorrectOption);
        Assert.True(OnHost("Ana").Correct);
        Assert.False(OnHost("Bia").Correct);
    }

    [Fact]
    public void PlacarInformaDeOndeEParaOndeCadaUmVai()
    {
        StartWith("Ana", "Bia", "Caio");
        Answer("Ana", 0); Answer("Bia", 1); Answer("Caio", 2);
        Wait(Timings.SuspenseSeconds);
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
        Assert.NotNull(Skip());
        Answer("Ana", 2);
        Assert.NotNull(Skip());
        Wait(Timings.SuspenseSeconds);
        Assert.Null(Skip());
        Assert.Equal(GamePhase.Ranking, match.Phase);
        Assert.Null(Skip());
        Assert.Equal(GamePhase.QuestionOpen, match.Phase);
        Assert.False(OnHost("Ana").Answered);
    }

    [Fact]
    public void PartidaVaiAteOFinalSemOAnfitriaoTocarEmNada()
    {
        StartWith("Ana");
        for (var i = 1; i <= 16; i++)
        {
            Assert.Equal((GamePhase.QuestionOpen, i), (match.Phase, match.ViewForHost(now).QuestionNumber));
            Answer("Ana", 2);
            Wait(Timings.SuspenseSeconds); Wait(Timings.RevealSeconds);
            Assert.Equal(GamePhase.Ranking, match.Phase);
            Assert.Equal(8000, match.ViewForHost(now).RemainingMs);
            Wait(Timings.RankingSeconds);
        }
        Assert.Equal(GamePhase.Finished, match.Phase);
        Wait(3600);
        Assert.Equal(GamePhase.Finished, match.Phase);
    }

    [Fact]
    public void PlacarEsperaSeNinguemEstiverConectado()
    {
        StartWith("Ana");
        Answer("Ana", 2);
        Wait(Timings.SuspenseSeconds); Wait(Timings.RevealSeconds);
        match.Leave("Ana", now);
        Wait(3600);
        Assert.Equal(GamePhase.Ranking, match.Phase);
        Assert.Null(match.Return("Ana", "Ana"));
        Wait(0);
        Assert.Equal(GamePhase.QuestionOpen, match.Phase);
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
            Wait(Timings.SuspenseSeconds); Wait(Timings.RevealSeconds);
            Assert.Null(Skip());
        }
        Assert.Equal(GamePhase.Finished, match.Phase);
        Assert.Equal(2_665_000, OnHost("Ana").Balance);

        match.Leave("Bia", now);
        Assert.Null(match.Restart(LeaderId));
        Assert.Equal(GamePhase.Lobby, match.Phase);
        Assert.Equal(0, Assert.Single(match.Players).Balance);
        Assert.Null(match.Start("Ana", now));
    }

    [Fact]
    public void QuemLideraPodeCancelarOComecoEQuemFaltavaEntra()
    {
        Assert.Null(match.Join("Ana", "Ana"));
        Assert.Null(match.Join("Bia", "Bia"));
        Assert.Null(match.Start("Ana", now));
        Assert.NotNull(match.Restart("Bia"));
        Assert.Null(match.Restart("Ana"));
        Wait(3600);
        Assert.Equal((GamePhase.Lobby, 0), (match.Phase, match.ViewForHost(now).QuestionNumber));
        Assert.Null(match.Join("Caio", "Caio"));
        Assert.Null(match.Restart("Ana"));
        Assert.Equal(3, match.Players.Count);
        Assert.Null(match.Start("Ana", now));
        Wait(Timings.CountdownSeconds);
        Assert.Equal((GamePhase.QuestionOpen, 1), (match.Phase, match.ViewForHost(now).QuestionNumber));
    }

    [Fact]
    public void ReiniciarNoMeioZeraTudoENaoDeixaAPerguntaParaTras()
    {
        StartWith("Ana", "Bia");
        Answer("Ana", 2); Answer("Bia", 0);
        Wait(Timings.SuspenseSeconds); Skip(); Skip();
        Answer("Ana", 2);
        match.Leave("Bia", now);
        Assert.Equal(GamePhase.Suspense, match.Phase);
        Assert.Null(match.Restart("Ana"));
        var host = match.ViewForHost(now);
        Assert.Null(host.Question);
        Assert.Equal((0, 0, false), (Assert.Single(host.Players).Balance, host.Players[0].CorrectCount, host.Players[0].Answered));
        Assert.Null(match.Return("Bia", "Bia"));
        Assert.Equal(2, match.Players.Count);
    }

    [Fact]
    public void EncerrarMostraOsPontosAteAquiSemContarAPerguntaAberta()
    {
        StartWith("Ana", "Bia");
        Assert.False(match.ViewForPlayer("Ana", now)!.CanFinish);
        Assert.NotNull(match.Finish("Ana"));
        Answer("Ana", 0); Answer("Bia", 2);
        Assert.NotNull(match.Finish("Ana"));
        Wait(Timings.SuspenseSeconds); Skip(); Skip();
        Answer("Ana", 2);
        Assert.NotNull(match.Finish("Bia"));
        Assert.True(match.ViewForPlayer("Ana", now)!.CanFinish);
        Assert.Null(match.Finish("Ana"));
        Wait(3600);
        Assert.Equal(GamePhase.Finished, match.Phase);
        Assert.Equal((0, 2), (OnHost("Ana").Balance, OnHost("Ana").Rank));
        Assert.Equal((1000, 1), (OnHost("Bia").Balance, OnHost("Bia").Rank));
        Assert.Null(match.Restart("Ana"));
    }

    [Fact]
    public void QuemVoltaMantemSaldoEAcertosESoPerdeOQueNaoRespondeu()
    {
        StartWith("Ana", "Bia");
        Answer("Ana", 2); Answer("Bia", 0);
        Wait(Timings.SuspenseSeconds); Wait(Timings.RevealSeconds);
        match.Leave("Ana", now);
        Skip();
        Answer("Bia", 2);
        Assert.Equal(GamePhase.Suspense, match.Phase);
        Wait(Timings.SuspenseSeconds); Wait(Timings.RevealSeconds);

        Assert.Null(match.Return("Ana", "Ana"));
        Assert.Equal((true, 1000, 1), (OnHost("Ana").Connected, OnHost("Ana").Balance, OnHost("Ana").CorrectCount));
        Skip();
        Answer("Bia", 2);
        Assert.Equal(GamePhase.QuestionOpen, match.Phase);
        Answer("Ana", 2);
        Assert.Equal(GamePhase.Suspense, match.Phase);
    }

    [Fact]
    public void QuemCaiuNaSalaPodeVoltarDepoisDoInicioMasEstranhoNao()
    {
        Assert.Null(match.Join("Bia", "Bia"));
        match.Leave("Bia", now);
        StartWith("Ana");
        Assert.NotNull(match.Join("Caio", "Caio"));
        Assert.Null(match.Return("Bia", "Bia"));
        Assert.Equal((1, 0), (OnHost("Bia").Position, OnHost("Bia").Balance));
        Assert.NotNull(match.Return("Outra", "ana"));
    }

    [Fact]
    public void ClassificacaoPriorizaAcertosMesmoComMenosDinheiro()
    {
        StartWith("Ana", "Bia");
        for (var i = 0; i < 16; i++)
        {
            Answer("Ana", i < 10 ? 2 : 0); Answer("Bia", i == 15 ? 2 : 0);
            Wait(Timings.SuspenseSeconds); Wait(Timings.RevealSeconds);
            Skip();
        }
        var (ana, bia) = (match.ViewForPlayer("Ana", now)!, match.ViewForPlayer("Bia", now)!);
        Assert.Equal((10, 1, false), (ana.CorrectCount, ana.Rank, ana.BestTiebreak));
        Assert.Equal((1, 2, true), (bia.CorrectCount, bia.Rank, bia.BestTiebreak));
        Assert.Equal((0, 1), (OnHost("Ana").Position, OnHost("Bia").Position));
    }

    [Fact]
    public void EmpateEmDinheiroTemMaisDeUmJogadorMaisRicoMesmoComAcertosDiferentes()
    {
        StartWith("Ana", "Bia");
        // R$ 1.000 + R$ 2.000 para Ana; R$ 3.000 para Bia.
        for (var i = 0; i < 3; i++)
        {
            Answer("Ana", i < 2 ? 2 : 0); Answer("Bia", i == 2 ? 2 : 0);
            Wait(Timings.SuspenseSeconds); Wait(Timings.RevealSeconds);
            Skip();
        }
        Assert.True(match.ViewForPlayer("Ana", now)!.BestTiebreak);
        Assert.True(match.ViewForPlayer("Bia", now)!.BestTiebreak);
        Assert.Equal((1, 2), (OnHost("Ana").Rank, OnHost("Bia").Rank));
    }

    [Fact]
    public void DinheiroDesempataAcertosEEmpateTotalDivideAColocacao()
    {
        StartWith("Brenda", "Diego", "Marcelo", "Claude");
        // Todos com um acerto, menos Brenda; o de Claude vale mais por ser na segunda pergunta.
        Answer("Brenda", 0); Answer("Diego", 2); Answer("Marcelo", 2); Answer("Claude", 0);
        Wait(Timings.SuspenseSeconds); Wait(Timings.RevealSeconds);
        Skip();
        Answer("Brenda", 0); Answer("Diego", 0); Answer("Marcelo", 0); Answer("Claude", 2);
        Wait(Timings.SuspenseSeconds);

        var board = match.ViewForHost(now).Players.OrderBy(p => p.Position).Select(p => (p.Rank, p.Name));
        Assert.Equal([(1, "Claude"), (2, "Diego"), (2, "Marcelo"), (4, "Brenda")], board);
        Assert.Equal((3, 1), (OnHost("Claude").PreviousRank, OnHost("Claude").Rank));
        Assert.Equal(2, match.ViewForPlayer("Marcelo", now)!.Rank);
    }

    [Fact]
    public void TemposEscolhidosNaSalaValemDentroDosLimites()
    {
        Assert.Null(match.Join("Ana", "Ana"));
        Assert.Null(match.Configure("Ana", "Milhão", 10, ["V"], new PhaseTimings(4, 45, 999, 0, 10)));
        var chosen = match.ViewForPlayer("Ana", now)!.Settings!.Timings;
        Assert.Equal((30, 1), (chosen.SuspenseSeconds, chosen.RevealSeconds));
        Assert.Null(match.Start("Ana", now));
        Assert.Equal(4_000, match.ViewForHost(now).RemainingMs);
        Wait(4);
        Assert.Equal(45_000, match.ViewForHost(now).RemainingMs);
    }

    [Fact]
    public void ContagemAntecedeAPrimeiraPerguntaSemRevelala()
    {
        Assert.Null(match.Join("Ana", "Ana"));
        Assert.Null(match.Start("Ana", now));
        Assert.Equal(GamePhase.Countdown, match.Phase);
        Assert.Null(match.ViewForHost(now).Question);
        Assert.Null(match.ViewForPlayer("Ana", now)!.Question);
        Assert.NotNull(match.Answer("Ana", 2, now));
        Wait(4.9);
        Assert.Equal(GamePhase.Countdown, match.Phase);
        Wait(0.1);
        Assert.Equal((GamePhase.QuestionOpen, 1), (match.Phase, match.ViewForHost(now).QuestionNumber));
    }

    [Fact]
    public void SoQuemEntrouPrimeiroComanda()
    {
        Assert.Null(match.Join("Ana", "Ana"));
        Assert.Null(match.Join("Bia", "Bia"));
        Assert.NotNull(match.Configure("Bia", "Milhão", 10, ["V"], Timings));
        Assert.NotNull(match.Start("Bia", now));
        Assert.Null(match.ViewForPlayer("Bia", now)!.Settings);
        Assert.Equal((false, "Ana"), (match.ViewForPlayer("Bia", now)!.IsLeader, match.ViewForPlayer("Bia", now)!.LeaderName));
        Assert.NotNull(match.ViewForPlayer("Ana", now)!.Settings);

        Assert.Null(match.Configure("Ana", "Milhão", 10, [], Timings));
        Assert.NotNull(match.Start("Ana", now));
        Assert.Null(match.Configure("Ana", "Milhão", 10, ["V", "inexistente"], Timings));
        Assert.Equal("V", Assert.Single(match.ViewForHost(now).SelectedSubjects).Code);
        Assert.Null(match.Start("Ana", now));
    }

    [Fact]
    public void LiderancaPassaAdianteNaQuedaEVoltaComQuemEntrouPrimeiro()
    {
        Assert.Null(match.Join("Ana", "Ana"));
        Assert.Null(match.Join("Bia", "Bia"));
        match.Leave("Ana", now);
        Assert.Equal("Bia", LeaderId);
        Assert.Null(match.Return("Ana", "Ana"));
        Assert.Equal("Ana", LeaderId);

        Assert.Null(match.Start("Ana", now));
        match.Leave("Ana", now);
        Assert.Equal("Bia", LeaderId);
        Assert.Null(match.Return("Ana", "Ana"));
        Assert.Equal("Ana", LeaderId);
    }

    /// <summary>Partida no módulo sem dificuldade, com a quantidade de perguntas escolhida.</summary>
    private void StartTimed(int count, params string[] names)
    {
        foreach (var name in names) Assert.Null(match.Join(name, name));
        Assert.Null(match.Configure(LeaderId, "Trivia", count, [], Timings));
        Assert.Null(match.Start(LeaderId, now));
        Wait(Timings.CountdownSeconds);
    }
    private void AnswerAfter(double seconds, string id, int option) { Wait(seconds); Answer(id, option); }

    [Fact]
    public void ModuloSemDificuldadeUsaAQuantidadeEscolhida()
    {
        StartTimed(6, "Ana");
        for (var i = 1; i <= 6; i++)
        {
            Assert.Equal((i, 6, 0), (match.ViewForHost(now).QuestionNumber, match.ViewForHost(now).TotalQuestions, match.ViewForHost(now).Prize));
            Answer("Ana", 2);
            Wait(Timings.SuspenseSeconds); Skip(); Skip();
        }
        Assert.Equal((GamePhase.Finished, 6), (match.Phase, OnHost("Ana").CorrectCount));
    }

    [Theory]
    [InlineData(-1, 5)]
    [InlineData(7, 7)]
    [InlineData(999, 12)]
    public void QuantidadeFicaEntreOMinimoEOQueOModuloTem(int asked, int expected)
    {
        Assert.Null(match.Join("Ana", "Ana"));
        Assert.Null(match.ViewForPlayer("Ana", now)!.Settings!.QuestionCount);
        Assert.Null(match.Configure("Ana", "Trivia", asked, ["V"], Timings));
        Assert.Equal(new QuestionCountRange(expected, 5, 12), match.ViewForPlayer("Ana", now)!.Settings!.QuestionCount);
        Assert.NotNull(match.Configure("Ana", "inexistente", 5, [], Timings));
        Assert.Null(match.Configure("Ana", "Milhão", 5, [], Timings));
        Assert.Equal("V", Assert.Single(match.ViewForHost(now).SelectedSubjects).Code);
        Assert.Equal(16, match.ViewForHost(now).TotalQuestions);
    }

    [Fact]
    public void AcertosValemMaisQueVelocidadeEOMenorTempoDesempata()
    {
        StartTimed(5, "Ana", "Bia", "Caio");
        AnswerAfter(1, "Caio", 0); AnswerAfter(1.5, "Bia", 2); AnswerAfter(3, "Ana", 2);
        Assert.Null(OnHost("Bia").AnswerMs);
        Assert.Equal(0, OnHost("Bia").TotalMs);
        Wait(Timings.SuspenseSeconds);
        Assert.Equal([(1, "Bia", 2500), (2, "Ana", 5500), (3, "Caio", 1000)],
            match.ViewForHost(now).Players.OrderBy(p => p.Position).Select(p => (p.Rank, p.Name, p.TotalMs)));
        Assert.True(OnHost("Bia").BestTiebreak);
        Assert.False(OnHost("Caio").BestTiebreak);
    }

    [Fact]
    public void TempoIgualNaTelaEEmpate()
    {
        StartTimed(5, "Ana", "Bia");
        AnswerAfter(2.01, "Ana", 2); AnswerAfter(0.03, "Bia", 2);
        Wait(Timings.SuspenseSeconds);
        Assert.Equal((1, 1, 2000), (OnHost("Ana").Rank, OnHost("Bia").Rank, OnHost("Bia").TotalMs));
    }

    [Fact]
    public void FicarSemResponderSomaOTempoInteiro()
    {
        Assert.Null(match.Join("Caio", "Caio"));
        match.Leave("Caio", now);
        StartTimed(5, "Ana", "Bia");
        AnswerAfter(3, "Ana", 0);
        match.Leave("Bia", now);
        Wait(Timings.SuspenseSeconds); Skip();
        Assert.Equal((3000, 20_000), (OnHost("Ana").TotalMs, OnHost("Bia").TotalMs));
        // Quem caiu na sala e só volta agora também perdeu a primeira.
        Assert.Null(match.Return("Caio", "Caio"));
        Assert.Equal(20_000, OnHost("Caio").TotalMs);
        Assert.Null(match.Restart(LeaderId));
        Assert.All(match.Players, p => Assert.Equal(0, p.TotalMs));
    }

    [Fact]
    public void PersonagemSoMudaNaSalaENaoSeRepete()
    {
        Assert.Null(match.Join("Ana", "Ana"));
        Assert.Null(match.Join("Bia", "Bia"));
        Assert.Equal((0, 1), (OnHost("Ana").Seat, OnHost("Bia").Seat));
        Assert.NotNull(match.ChooseCharacter("Bia", 0));
        Assert.NotNull(match.ChooseCharacter("Bia", -1));
        Assert.NotNull(match.ChooseCharacter("Bia", Player.Characters));
        Assert.Null(match.ChooseCharacter("Ana", 26));
        Assert.Equal([1], match.ViewForPlayer("Ana", now)!.TakenSeats!);
        Assert.Equal(["Ana", "Bia"], match.ViewForHost(now).Players.Select(p => p.Name));
        // Quem entra depois recebe uma cor que ninguém usa: 0 está livre, mas 1 e 2 (26 % 12) não.
        Assert.Null(match.Join("Caio", "Caio"));
        Assert.Null(match.Join("Duda", "Duda"));
        Assert.Equal((0, 3), (OnHost("Caio").Seat, OnHost("Duda").Seat));

        Assert.Null(match.Start("Ana", now));
        Assert.NotNull(match.ChooseCharacter("Ana", 50));
        Assert.Null(match.ViewForPlayer("Ana", now)!.TakenSeats);
        Assert.Null(match.Restart("Ana"));
        Assert.Equal(26, OnHost("Ana").Seat);
    }

    [Fact]
    public void QuemCaiNaSalaVoltaComOMesmoPersonagemSeEstiverLivre()
    {
        Assert.Null(match.Join("Ana", "Ana"));
        Assert.Null(match.Join("Bia", "Bia"));
        Assert.Null(match.ChooseCharacter("Bia", 100));
        match.Leave("Bia", now);
        Assert.Null(match.Return("Bia", "Bia"));
        Assert.Equal(100, OnHost("Bia").Seat);
        match.Leave("Bia", now);
        Assert.Null(match.ChooseCharacter("Ana", 100));
        Assert.Null(match.Return("Bia", "Bia"));
        Assert.NotEqual(100, OnHost("Bia").Seat);
    }
}
