using RespondaRapido.Domain;
using RespondaRapido.Infrastructure;

namespace RespondaRapido.Tests;

public class CsvQuestionFileTests
{
    [Fact]
    public void ComDificuldadeSegueAEscada()
    {
        var module = CsvQuestionFile.Parse("M", ["\uFEFFNUMERO;PERGUNTA;RESP1;RESP2;RESP3;RESP4;CERTA;DIFI;MATERIA", "1;P?;a;b;c;d;3;A;C", "2;P?;a;b;c;d;3;Z;C"], out var ignored);
        Assert.Equal((Tiebreak.Money, 1), (module.Tiebreak, ignored));
        Assert.Equal(new Subject("C", "Ciências"), Assert.Single(module.Subjects));
        Assert.Equal((2, 'A'), (module.Questions[0].CorrectOption, module.Questions[0].Difficulty));
    }

    [Fact]
    public void SemDificuldadeValeOTempoEAsColunasPodemVirEmOutraOrdem()
    {
        var module = CsvQuestionFile.Parse("T", ["Certa,Pergunta,Resp1,Resp2,Resp3,Resp4", "1,\"Um, dois?\",a,b,c,d", "5,P?,a,b,c,d", "1,P?,a,b,c", ""], out var ignored);
        Assert.Equal((Tiebreak.Time, 2), (module.Tiebreak, ignored));
        Assert.Equal(("Um, dois?", 0), (Assert.Single(module.Questions).Text, module.Questions[0].CorrectOption));
        Assert.Empty(module.Subjects);
    }

    [Fact]
    public void ArquivoSemAsColunasDizOQueFalta() =>
        Assert.Contains("CERTA", Assert.Throws<FormatException>(() => CsvQuestionFile.Parse("X", ["PERGUNTA;RESP1;RESP2;RESP3;RESP4", "P;a;b;c;d"], out _)).Message);
}
