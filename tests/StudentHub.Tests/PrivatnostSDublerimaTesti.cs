using Moq;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Profil.Privatnost;
using StudentHub.Web.Services.Profil.Privatnost.Prikaz;
using StudentHub.Web.Services.Profil.Privatnost.Strategije;
using StudentHub.Web.Services.Vjestine;

namespace StudentHub.Tests;

/// <summary>Strategije, dekoratori i sastavljac prikaza, s mockovima (TIM4-204).</summary>
public class PrivatnostSDublerimaTesti
{
    private static readonly KontekstGledanja Gost = new(1, null, false);
    private static readonly KontekstGledanja Stranac = new(1, 2, false);
    private static readonly KontekstGledanja Suradnik = new(1, 2, true);

    private static void Provjeri(IStrategijaVidljivosti s, RazinaVidljivosti razina, bool gost, bool stranac, bool suradnik)
    {
        Assert.Equal(razina, s.Razina);
        Assert.Equal(gost, s.SmijeVidjeti(Gost));
        Assert.Equal(stranac, s.SmijeVidjeti(Stranac));
        Assert.Equal(suradnik, s.SmijeVidjeti(Suradnik));
    }

    [Fact] public void Javno() => Provjeri(new SviVide(), RazinaVidljivosti.Javno, true, true, true);
    [Fact] public void SamoZaPrijavljene() => Provjeri(new SamoPrijavljeni(), RazinaVidljivosti.SamoPrijavljeni, false, true, true);
    [Fact] public void SamoZaSuradnike() => Provjeri(new SamoSuradnici(), RazinaVidljivosti.SamoSuradnici, false, false, true);
    [Fact] public void Privatno() => Provjeri(new Nitko(), RazinaVidljivosti.Privatno, false, false, false);

    [Fact]
    public void Kontekst_PrepoznajeVlasnika()
    {
        Assert.True(new KontekstGledanja(1, 1, false).JeVlasnik);
        Assert.False(Stranac.JeVlasnik);
        Assert.False(Gost.JeVlasnik);
    }

    [Fact]
    public void Provjera_NepoznataRazinaNeDajePristup()
    {
        var provjera = new ProvjeraVidljivosti(
            new IStrategijaVidljivosti[] { new SviVide(), new SamoPrijavljeni(), new SamoSuradnici(), new Nitko() },
            new KatalogRazinaVidljivosti());

        Assert.False(provjera.Smije((RazinaVidljivosti)99, Suradnik));
    }

    [Fact]
    public void Katalog_NepoznatDioIRazina()
    {
        var katalog = new KatalogRazinaVidljivosti();
        var postavke = new PostavkeVidljivosti(default, default, default, default);

        Assert.Equal("Javno", katalog.Opis(RazinaVidljivosti.Javno).Naziv);
        Assert.Throws<ArgumentOutOfRangeException>(() => katalog.Zadano((DioProfila)99));
        Assert.Throws<ArgumentOutOfRangeException>(() => postavke.Razina((DioProfila)99));
    }

    // --- dekoratori ---

    private static IPrikazProfila Unutarnji()
    {
        var m = new Mock<IPrikazProfila>();
        m.Setup(p => p.Id).Returns(3);
        m.Setup(p => p.Ime).Returns("Ana");
        m.Setup(p => p.Prezime).Returns("Marić");
        m.Setup(p => p.PunoIme).Returns("Ana Marić");
        m.Setup(p => p.Inicijali).Returns("AM");
        m.Setup(p => p.ProfilnaSlikaUrl).Returns("/a.png");
        m.Setup(p => p.Biografija).Returns("Bio");
        m.Setup(p => p.DatumRegistracije).Returns(new DateTime(2026, 1, 1));
        m.Setup(p => p.Email).Returns("ana@test.hr");
        m.Setup(p => p.Vjestine).Returns(new[] { "C#" });
        m.Setup(p => p.Projekti).Returns(new[] { new ProjektSazetak(1, "P") });
        m.Setup(p => p.SkriveniDijelovi).Returns(new HashSet<DioProfila>());
        return m.Object;
    }

    [Theory]
    [InlineData(DioProfila.Email)]
    [InlineData(DioProfila.Vjestine)]
    [InlineData(DioProfila.Projekti)]
    public void Dekorator_SkrivaSamoSvojDio(DioProfila dio)
    {
        var u = Unutarnji();
        IPrikazProfila p = dio switch
        {
            DioProfila.Email => new SakrijEmail(u),
            DioProfila.Vjestine => new SakrijVjestine(u),
            _ => new SakrijProjekte(u)
        };

        Assert.Equal(3, p.Id);
        Assert.Equal("Ana", p.Ime);
        Assert.Equal("Marić", p.Prezime);
        Assert.Equal("Ana Marić", p.PunoIme);
        Assert.Equal("AM", p.Inicijali);
        Assert.Equal("/a.png", p.ProfilnaSlikaUrl);
        Assert.Equal("Bio", p.Biografija);
        Assert.Equal(new DateTime(2026, 1, 1), p.DatumRegistracije);
        Assert.Equal(dio == DioProfila.Email, p.Email is null);
        Assert.Equal(dio == DioProfila.Vjestine, p.Vjestine.Count == 0);
        Assert.Equal(dio == DioProfila.Projekti, p.Projekti.Count == 0);
        Assert.Equal(dio, Assert.Single(p.SkriveniDijelovi));
    }

    // --- sastavljac i servisi nad njim ---

    private static (SastavljacPrikaza, Mock<IProvjeraSuradnje>) Sastavljac(TestBaza b, bool smije)
    {
        var vjestine = new Mock<IVjestineKorisnikaCitanje>();
        vjestine.Setup(v => v.DohvatiAsync(It.IsAny<int>()))
            .ReturnsAsync(new SazetakVjestina(new[] { new VjestinaStavka(1, "C#") }));
        var provjera = new Mock<IProvjeraVidljivosti>();
        provjera.Setup(p => p.Smije(It.IsAny<RazinaVidljivosti>(), It.IsAny<KontekstGledanja>())).Returns(smije);
        var suradnje = new Mock<IProvjeraSuradnje>();
        return (new SastavljacPrikaza(b.Db, vjestine.Object, provjera.Object, suradnje.Object), suradnje);
    }

    [Fact]
    public async Task Sastavljac_SuradnjuProvjeravaSamoKadTreba()
    {
        using var b = new TestBaza();
        var (sastavljac, suradnje) = Sastavljac(b, true);

        await sastavljac.SastaviAsync(b.Ana, b.Ivan.Id);
        suradnje.Verify(s => s.SuSuradniciAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);

        b.Ana.VidljivostEmaila = RazinaVidljivosti.SamoSuradnici;
        await sastavljac.SastaviAsync(b.Ana, null);
        await sastavljac.SastaviAsync(b.Ana, b.Ana.Id);
        suradnje.Verify(s => s.SuSuradniciAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);

        await sastavljac.SastaviAsync(b.Ana, b.Ivan.Id);
        suradnje.Verify(s => s.SuSuradniciAsync(b.Ivan.Id, b.Ana.Id), Times.Once);
    }

    [Theory]
    [InlineData(RazinaVidljivosti.SamoPrijavljeni, false, StatusPregleda.ZahtijevaPrijavu)]
    [InlineData(RazinaVidljivosti.SamoPrijavljeni, true, StatusPregleda.Nedostupan)]
    [InlineData(RazinaVidljivosti.SamoSuradnici, false, StatusPregleda.Nedostupan)]
    [InlineData(RazinaVidljivosti.Privatno, false, StatusPregleda.Nedostupan)]
    public async Task Sastavljac_ZatvorenProfil(RazinaVidljivosti razina, bool prijavljen, StatusPregleda ocekivano)
    {
        using var b = new TestBaza();
        b.Ana.VidljivostProfila = razina;

        var rezultat = await Sastavljac(b, false).Item1.SastaviAsync(b.Ana, prijavljen ? b.Ivan.Id : null);

        Assert.Equal(ocekivano, rezultat.Status);
    }

    [Fact]
    public async Task Pregled_ProsljedujeSastavljacuSamoPostojecegKorisnika()
    {
        using var b = new TestBaza();
        var sastavljac = new Mock<ISastavljacPrikaza>();
        sastavljac.Setup(s => s.SastaviAsync(It.IsAny<Korisnik>(), 5))
            .ReturnsAsync(RezultatPregleda.Bez(StatusPregleda.Nedostupan));
        var servis = new PregledProfilaServis(b.Db, sastavljac.Object);

        Assert.Equal(StatusPregleda.NijePronadjen, (await servis.PregledajAsync(9999, 5)).Status);
        Assert.Equal(StatusPregleda.Nedostupan, (await servis.PregledajAsync(b.Ana.Id, 5)).Status);
        sastavljac.Verify(s => s.SastaviAsync(It.IsAny<Korisnik>(), 5), Times.Once);
    }

    [Fact]
    public async Task Pretraga_IzbacujeNedostupneIPrazanUpit()
    {
        using var b = new TestBaza();
        var sastavljac = new Mock<ISastavljacPrikaza>();
        sastavljac.Setup(s => s.SastaviAsync(It.IsAny<Korisnik>(), null))
            .ReturnsAsync(RezultatPregleda.Bez(StatusPregleda.Nedostupan));
        var servis = new PretragaKorisnikaServis(b.Db, sastavljac.Object);

        Assert.Empty(await servis.TraziAsync(null, null));
        Assert.Empty(await servis.TraziAsync("Ana", null));
        sastavljac.Verify(s => s.SastaviAsync(It.IsAny<Korisnik>(), null), Times.Once);
    }

    [Fact]
    public async Task Suradnja_VrijediUObaSmjeraIZaSamogSebe()
    {
        using var b = new TestBaza();
        var provjera = new ProvjeraSuradnje(b.Db);
        Assert.True(await provjera.SuSuradniciAsync(b.Ana.Id, b.Ana.Id));
        Assert.False(await provjera.SuSuradniciAsync(b.Ana.Id, b.Ivan.Id));

        b.DodajUTim(b.Ivan);

        Assert.True(await provjera.SuSuradniciAsync(b.Ana.Id, b.Ivan.Id));
        Assert.True(await provjera.SuSuradniciAsync(b.Ivan.Id, b.Ana.Id));
    }
}
