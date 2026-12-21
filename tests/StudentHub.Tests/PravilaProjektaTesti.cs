using StudentHub.Web.Models;
using StudentHub.Web.Services.Projekti;
using StudentHub.Web.Services.Projekti.Materijali;
using StudentHub.Web.Services.Projekti.Pravila;
using StudentHub.Web.Services.Projekti.Status;

namespace StudentHub.Tests;

/// <summary>
/// Jedinicni testovi pojedinacnih pravila modula 2 (TIM4-205).
/// Pravila su male klase bez stanja, pa se testiraju izravno, bez servisa iznad njih.
/// </summary>
public class PravilaProjektaTesti
{
    private static NoviProjekt Podaci(string naziv = "Naziv", string opis = "Opis", int kategorijaId = 1) =>
        new(naziv, opis, kategorijaId, true);

    // ---------- NazivJeObavezan ----------

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task NazivJeObavezan_odbija_prazan_naziv(string naziv)
    {
        using var baza = new TestBaza();
        var greska = await new NazivJeObavezan().ProvjeriAsync(Podaci(naziv: naziv), baza.Ana.Id, baza.Db);

        Assert.Equal("Naziv projekta ne smije biti prazan.", greska);
    }

    [Fact]
    public async Task NazivJeObavezan_odbija_naziv_duzi_od_150_znakova()
    {
        using var baza = new TestBaza();
        var predug = new string('a', 151);

        var greska = await new NazivJeObavezan().ProvjeriAsync(Podaci(naziv: predug), baza.Ana.Id, baza.Db);

        Assert.Equal("Naziv smije imati najviše 150 znakova.", greska);
    }

    [Fact]
    public async Task NazivJeObavezan_prihvaca_naziv_od_tocno_150_znakova()
    {
        using var baza = new TestBaza();
        var granicni = new string('a', 150);

        Assert.Null(await new NazivJeObavezan().ProvjeriAsync(Podaci(naziv: granicni), baza.Ana.Id, baza.Db));
    }

    [Fact]
    public async Task NazivJeObavezan_prihvaca_uobicajen_naziv()
    {
        using var baza = new TestBaza();
        Assert.Null(await new NazivJeObavezan().ProvjeriAsync(Podaci(), baza.Ana.Id, baza.Db));
    }

    // ---------- OpisJeObavezan ----------

    [Fact]
    public async Task OpisJeObavezan_odbija_prazan_opis()
    {
        using var baza = new TestBaza();
        var greska = await new OpisJeObavezan().ProvjeriAsync(Podaci(opis: "  "), baza.Ana.Id, baza.Db);

        Assert.Equal("Opis projekta ne smije biti prazan.", greska);
    }

    [Fact]
    public async Task OpisJeObavezan_odbija_opis_duzi_od_2000_znakova()
    {
        using var baza = new TestBaza();
        var greska = await new OpisJeObavezan()
            .ProvjeriAsync(Podaci(opis: new string('a', 2001)), baza.Ana.Id, baza.Db);

        Assert.Equal("Opis smije imati najviše 2000 znakova.", greska);
    }

    [Fact]
    public async Task OpisJeObavezan_prihvaca_opis_od_tocno_2000_znakova()
    {
        using var baza = new TestBaza();
        Assert.Null(await new OpisJeObavezan()
            .ProvjeriAsync(Podaci(opis: new string('a', 2000)), baza.Ana.Id, baza.Db));
    }

    // ---------- KategorijaMoraPostojati ----------

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task KategorijaMoraPostojati_trazi_odabir_kad_nista_nije_odabrano(int kategorijaId)
    {
        using var baza = new TestBaza();
        var greska = await new KategorijaMoraPostojati()
            .ProvjeriAsync(Podaci(kategorijaId: kategorijaId), baza.Ana.Id, baza.Db);

        Assert.Equal("Odaberite kategoriju projekta.", greska);
    }

    [Fact]
    public async Task KategorijaMoraPostojati_odbija_nepostojecu_kategoriju()
    {
        using var baza = new TestBaza();
        var greska = await new KategorijaMoraPostojati()
            .ProvjeriAsync(Podaci(kategorijaId: 9999), baza.Ana.Id, baza.Db);

        Assert.Equal("Odabrana kategorija ne postoji.", greska);
    }

    [Fact]
    public async Task KategorijaMoraPostojati_prihvaca_postojecu_kategoriju()
    {
        using var baza = new TestBaza();
        var greska = await new KategorijaMoraPostojati()
            .ProvjeriAsync(Podaci(kategorijaId: baza.Projekt.KategorijaId), baza.Ana.Id, baza.Db);

        Assert.Null(greska);
    }

    // ---------- NazivJeJedinstvenPoVlasniku ----------

    [Fact]
    public async Task NazivJeJedinstvenPoVlasniku_odbija_naziv_koji_vlasnik_vec_ima()
    {
        using var baza = new TestBaza();
        var greska = await new NazivJeJedinstvenPoVlasniku()
            .ProvjeriAsync(Podaci(naziv: "Testni projekt"), baza.Ana.Id, baza.Db);

        Assert.Equal("Već imaš projekt s ovim nazivom.", greska);
    }

    [Fact]
    public async Task NazivJeJedinstvenPoVlasniku_dopusta_isti_naziv_drugom_vlasniku()
    {
        using var baza = new TestBaza();
        var greska = await new NazivJeJedinstvenPoVlasniku()
            .ProvjeriAsync(Podaci(naziv: "Testni projekt"), baza.Ivan.Id, baza.Db);

        Assert.Null(greska);
    }

    [Fact]
    public async Task NazivJeJedinstvenPoVlasniku_ne_gleda_obrisane_projekte()
    {
        using var baza = new TestBaza();
        var greska = await new NazivJeJedinstvenPoVlasniku()
            .ProvjeriAsync(Podaci(naziv: "Obrisani projekt"), baza.Ana.Id, baza.Db);

        Assert.Null(greska);
    }

    [Fact]
    public async Task NazivJeJedinstvenPoVlasniku_prazan_naziv_prepusta_drugom_pravilu()
    {
        using var baza = new TestBaza();
        // prazan naziv hvata NazivJeObavezan, ovo pravilo ga tiho propusta
        Assert.Null(await new NazivJeJedinstvenPoVlasniku().ProvjeriAsync(Podaci(naziv: "  "), baza.Ana.Id, baza.Db));
    }

    // ---------- pravila statusa ----------

    [Fact]
    public void StatusMoraBitiPoznat_prihvaca_vrijednost_iz_enumeracije()
    {
        var projekt = new Projekt { Naziv = "P", Opis = "O", Status = StatusProjekta.UIzradi };

        Assert.Null(new StatusMoraBitiPoznat().Provjeri(new PromjenaStatusa(projekt, StatusProjekta.Zavrsen)));
    }

    [Fact]
    public void StatusMoraBitiPoznat_odbija_vrijednost_izvan_enumeracije()
    {
        var projekt = new Projekt { Naziv = "P", Opis = "O", Status = StatusProjekta.UIzradi };

        var greska = new StatusMoraBitiPoznat().Provjeri(new PromjenaStatusa(projekt, (StatusProjekta)42));

        Assert.Equal("Nepoznat status projekta.", greska);
    }

    [Fact]
    public void ArhiviranSeNeVracaUIzradu_odbija_povratak_arhiviranog_u_izradu()
    {
        var projekt = new Projekt { Naziv = "P", Opis = "O", Status = StatusProjekta.Arhiviran };

        var greska = new ArhiviranSeNeVracaUIzradu().Provjeri(new PromjenaStatusa(projekt, StatusProjekta.UIzradi));

        Assert.Equal("Arhivirani projekt se ne može vratiti u izradu.", greska);
    }

    [Fact]
    public void ArhiviranSeNeVracaUIzradu_dopusta_arhiviranje_zavrsenog()
    {
        var projekt = new Projekt { Naziv = "P", Opis = "O", Status = StatusProjekta.Zavrsen };

        Assert.Null(new ArhiviranSeNeVracaUIzradu().Provjeri(new PromjenaStatusa(projekt, StatusProjekta.Arhiviran)));
    }

    [Fact]
    public void ArhiviranSeNeVracaUIzradu_dopusta_arhiviranom_ostanak_u_arhivi()
    {
        var projekt = new Projekt { Naziv = "P", Opis = "O", Status = StatusProjekta.Arhiviran };

        Assert.Null(new ArhiviranSeNeVracaUIzradu().Provjeri(new PromjenaStatusa(projekt, StatusProjekta.Arhiviran)));
    }

    // ---------- pravila datoteka ----------

    [Theory]
    [InlineData("slika.png")]
    [InlineData("slika.PNG")]
    [InlineData("fotka.jpg")]
    [InlineData("fotka.jpeg")]
    [InlineData("snimka.mp4")]
    [InlineData("rad.pdf")]
    public void DopusteniFormati_prihvaca_podrzane_nastavke(string naziv)
    {
        Assert.Null(new DopusteniFormati().Provjeri(new PredlozenaDatoteka(naziv, 1024)));
    }

    [Theory]
    [InlineData("virus.exe")]
    [InlineData("arhiva.zip")]
    [InlineData("bez-nastavka")]
    public void DopusteniFormati_odbija_ostale_nastavke(string naziv)
    {
        var greska = new DopusteniFormati().Provjeri(new PredlozenaDatoteka(naziv, 1024));

        Assert.Equal("Podržani su samo PNG, JPG, MP4 i PDF. Za ostalo dodaj poveznicu na repozitorij.", greska);
    }

    [Fact]
    public void NajvisePedesetMb_odbija_praznu_datoteku()
    {
        Assert.Equal("Datoteka je prazna.", new NajvisePedesetMb().Provjeri(new PredlozenaDatoteka("a.png", 0)));
    }

    [Fact]
    public void NajvisePedesetMb_odbija_datoteku_preko_granice()
    {
        var greska = new NajvisePedesetMb()
            .Provjeri(new PredlozenaDatoteka("a.png", NajvisePedesetMb.Granica + 1));

        Assert.NotNull(greska);
        Assert.Contains("najviše 50 MB", greska);
    }

    [Fact]
    public void NajvisePedesetMb_prihvaca_datoteku_tocno_na_granici()
    {
        Assert.Null(new NajvisePedesetMb().Provjeri(new PredlozenaDatoteka("a.png", NajvisePedesetMb.Granica)));
    }
}
