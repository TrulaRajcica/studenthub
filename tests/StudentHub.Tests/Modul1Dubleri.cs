using Moq;
using StudentHub.Web.Services;

namespace StudentHub.Tests;

/// <summary>Zajednicki mockovi za jedinicne testove modula 1 (TIM4-204).</summary>
internal static class Modul1Dubleri
{
    /// <summary>Prijavljen korisnik s danim id-jem, ili neprijavljen posjetitelj za null.</summary>
    public static Mock<ITrenutniKorisnik> Prijavljen(int? id)
    {
        var mock = new Mock<ITrenutniKorisnik>();
        mock.Setup(k => k.Id).Returns(id);
        return mock;
    }
}
