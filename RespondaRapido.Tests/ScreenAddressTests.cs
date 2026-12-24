using RespondaRapido.Infrastructure;

namespace RespondaRapido.Tests;

public class ScreenAddressTests
{
    [Theory]
    [InlineData("http://0.0.0.0:7000", "http://localhost:7000/")]
    [InlineData("http://[::]:7000", "http://localhost:7000/")]
    [InlineData("http://192.168.0.10:7000", "http://192.168.0.10:7000/")]
    public void SegueAPortaEmQueOServidorEscuta(string listening, string expected) =>
        Assert.Equal(expected, ScreenAddress.Resolve("", [listening])!.ToString());

    [Fact]
    public void EnderecoConfiguradoPrevaleceParaODesenvolvimentoComVite() =>
        Assert.Equal("http://localhost:5173/", ScreenAddress.Resolve("http://localhost:5173/", ["http://0.0.0.0:5078"])!.ToString());

    [Fact]
    public void ParaOutrosAparelhosTrocaLocalhostPeloIpDaRede() =>
        Assert.Equal("http://192.168.0.10:7000/", ScreenAddress.ForOtherDevices(new Uri("http://localhost:7000/"), "192.168.0.10").ToString());
}
