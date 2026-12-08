using StudentHub.Web.Services.Racun;

namespace StudentHub.Tests;

/// <summary>Pravila jacine lozinke: svako se testira samo za sebe, a zajedno preko ProvjeraLozinke (OCP).</summary>
public class PravilaLozinkeTesti
{
    private static ProvjeraLozinke Sva() => new(new IPraviloLozinke[]
    {
        new NajmanjeOsamZnakova(), new BarJedanBroj(), new BarJednoVelikoSlovo(), new NajviseSedamdesetDvaBajta()
    });

    [Theory]
    [InlineData("Abcdef1", false)]    // 7 znakova
    [InlineData("Abcdefg1", true)]    // tocno 8
    public void Duljina_NajmanjeOsamZnakova(string lozinka, bool dobra)
    {
        Assert.Equal(dobra, new NajmanjeOsamZnakova().Provjeri(lozinka) is null);
    }

    [Theory]
    [InlineData("Abcdefgh", false)]
    [InlineData("Abcdefg1", true)]
    public void Broj_BarJedanBroj(string lozinka, bool dobra)
    {
        Assert.Equal(dobra, new BarJedanBroj().Provjeri(lozinka) is null);
    }

    [Theory]
    [InlineData("abcdefg1", false)]
    [InlineData("abcdefg1A", true)]
    [InlineData("abcdefg1Č", true)]   // hrvatska velika slova se racunaju
    public void VelikoSlovo_BarJednoVelikoSlovo(string lozinka, bool dobra)
    {
        Assert.Equal(dobra, new BarJednoVelikoSlovo().Provjeri(lozinka) is null);
    }

    [Fact]
    public void Bajtovi_BrojeSeBajtoviANeZnakovi()
    {
        var pravilo = new NajviseSedamdesetDvaBajta();

        Assert.Null(pravilo.Provjeri(new string('a', 72)));
        Assert.NotNull(pravilo.Provjeri(new string('a', 73)));
        // 40 znakova, ali svaki "č" zauzima 2 bajta = 80 bajtova: bcrypt bi ga tiho skratio
        Assert.NotNull(pravilo.Provjeri(new string('č', 40)));
    }

    [Fact]
    public void Provjera_DobraLozinkaNemaGresaka()
    {
        Assert.Empty(Sva().Provjeri("Test123!"));
    }

    [Fact]
    public void Provjera_SlabaLozinkaVracaSvePrekrsenaPravila()
    {
        // "abc": prekratka, nema broja, nema velikog slova
        Assert.Equal(3, Sva().Provjeri("abc").Count);
    }

    // OCP: novo pravilo se dodaje novom klasom, ProvjeraLozinke se ne mijenja ni za redak.
    private sealed class ZabranjenaRijec : IPraviloLozinke
    {
        public string? Provjeri(string lozinka) =>
            lozinka.Contains("lozinka", StringComparison.OrdinalIgnoreCase) ? "Lozinka ne smije sadržavati riječ lozinka." : null;
    }

    [Fact]
    public void Provjera_NovoPraviloSeDodajeBezIzmjeneProvjere()
    {
        var provjera = new ProvjeraLozinke(new IPraviloLozinke[] { new NajmanjeOsamZnakova(), new ZabranjenaRijec() });

        Assert.Empty(provjera.Provjeri("Dobra1234"));
        Assert.Single(provjera.Provjeri("Moja Lozinka1"));
    }
}
