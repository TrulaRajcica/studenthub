using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using StudentHub.Web.Services.Pohrana;

namespace StudentHub.Tests;

/// <summary>
/// Testovi LokalnaPohranaDatoteka (TIM4-205).
///
/// Ovdje se disk <b>ne mockira</b>, jer je upravo rad s diskom ono sto ova klasa radi.
/// Umjesto toga, svaki test dobiva vlastitu privremenu mapu koja glumi wwwroot i
/// brise se na kraju, pa se repozitorij nikad ne dira.
/// Mockira se samo okolina (IWebHostEnvironment), da pokaze na tu mapu.
/// </summary>
public sealed class LokalnaPohranaTesti : IDisposable
{
    private readonly string _wwwroot;
    private readonly LokalnaPohranaDatoteka _pohrana;

    public LokalnaPohranaTesti()
    {
        _wwwroot = Path.Combine(Path.GetTempPath(), "studenthub-testovi", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_wwwroot);

        var okolina = new Mock<IWebHostEnvironment>();
        okolina.SetupGet(o => o.WebRootPath).Returns(_wwwroot);
        okolina.SetupGet(o => o.ContentRootPath).Returns(_wwwroot);
        okolina.SetupGet(o => o.EnvironmentName).Returns("Testing");
        okolina.SetupGet(o => o.WebRootFileProvider).Returns(new PhysicalFileProvider(_wwwroot));

        _pohrana = new LokalnaPohranaDatoteka(okolina.Object, NullLogger<LokalnaPohranaDatoteka>.Instance);
    }

    private static MemoryStream Sadrzaj(int bajtova = 4) => new(new byte[bajtova]);

    private string NaDisku(string url) =>
        Path.Combine(_wwwroot, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

    // ---------- spremanje ----------

    [Fact]
    public async Task SpremiAsync_stvarno_zapisuje_datoteku_na_disk()
    {
        var spremljena = await _pohrana.SpremiAsync(Sadrzaj(), "slika.png", "materijali");

        Assert.True(File.Exists(NaDisku(spremljena.Url)));
    }

    [Fact]
    public async Task SpremiAsync_stvara_mapu_ako_jos_ne_postoji()
    {
        await _pohrana.SpremiAsync(Sadrzaj(), "slika.png", "nova-mapa");

        Assert.True(Directory.Exists(Path.Combine(_wwwroot, "nova-mapa")));
    }

    [Fact]
    public async Task SpremiAsync_vraca_url_unutar_trazene_mape()
    {
        var spremljena = await _pohrana.SpremiAsync(Sadrzaj(), "slika.png", "materijali");

        Assert.StartsWith("/materijali/", spremljena.Url);
    }

    [Fact]
    public async Task SpremiAsync_cuva_izvorni_naziv_za_prikaz()
    {
        var spremljena = await _pohrana.SpremiAsync(Sadrzaj(), "moja slika.png", "materijali");

        Assert.Equal("moja slika.png", spremljena.NazivDatoteke);
    }

    [Fact]
    public async Task SpremiAsync_na_disk_ne_zapisuje_naziv_iz_uploada()
    {
        var spremljena = await _pohrana.SpremiAsync(Sadrzaj(), "slika.png", "materijali");

        // naziv na disku je nasumican, da korisnik ne moze pogoditi ni prepisati tudu datoteku
        Assert.DoesNotContain("slika", spremljena.Url);
        Assert.EndsWith(".png", spremljena.Url);
    }

    [Fact]
    public async Task SpremiAsync_odbacuje_putanju_iz_naziva_datoteke()
    {
        var spremljena = await _pohrana.SpremiAsync(Sadrzaj(), "../../tajno.png", "materijali");

        Assert.Equal("tajno.png", spremljena.NazivDatoteke);
        Assert.StartsWith("/materijali/", spremljena.Url);
        Assert.True(File.Exists(NaDisku(spremljena.Url)));
    }

    [Fact]
    public async Task SpremiAsync_vraca_stvarnu_velicinu_datoteke()
    {
        var spremljena = await _pohrana.SpremiAsync(Sadrzaj(1234), "slika.png", "materijali");

        Assert.Equal(1234, spremljena.Velicina);
    }

    [Fact]
    public async Task SpremiAsync_dvije_datoteke_istog_naziva_ne_prepisuju_jedna_drugu()
    {
        var prva = await _pohrana.SpremiAsync(Sadrzaj(), "slika.png", "materijali");
        var druga = await _pohrana.SpremiAsync(Sadrzaj(), "slika.png", "materijali");

        Assert.NotEqual(prva.Url, druga.Url);
        Assert.True(File.Exists(NaDisku(prva.Url)));
        Assert.True(File.Exists(NaDisku(druga.Url)));
    }

    [Fact]
    public async Task SpremiAsync_nastavak_pretvara_u_mala_slova()
    {
        var spremljena = await _pohrana.SpremiAsync(Sadrzaj(), "SLIKA.PNG", "materijali");

        Assert.EndsWith(".png", spremljena.Url);
    }

    // ---------- brisanje ----------

    [Fact]
    public async Task ObrisiAsync_brise_datoteku_koju_je_sama_spremila()
    {
        var spremljena = await _pohrana.SpremiAsync(Sadrzaj(), "slika.png", "materijali");

        await _pohrana.ObrisiAsync(spremljena.Url);

        Assert.False(File.Exists(NaDisku(spremljena.Url)));
    }

    [Fact]
    public async Task ObrisiAsync_nepostojecu_datoteku_tiho_preskace()
    {
        await _pohrana.ObrisiAsync("/materijali/ne-postoji.png");   // ne smije baciti iznimku
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("materijali/bez-kose-crte.png")]
    [InlineData("https://example.com/tuda.png")]
    public async Task ObrisiAsync_ignorira_sve_sto_nije_nas_relativni_url(string url)
    {
        await _pohrana.ObrisiAsync(url);   // ne smije baciti iznimku
    }

    [Fact]
    public async Task ObrisiAsync_ne_izlazi_izvan_wwwroota_preko_dvije_tocke()
    {
        // datoteka izvan wwwroota: pokusaj brisanja preko ".." mora je ostaviti netaknutom
        var izvan = Path.Combine(Path.GetTempPath(), $"studenthub-izvan-{Guid.NewGuid():N}.txt");
        await File.WriteAllTextAsync(izvan, "ne diraj");

        try
        {
            var naziv = Path.GetFileName(izvan);
            await _pohrana.ObrisiAsync($"/../{naziv}");

            Assert.True(File.Exists(izvan));
        }
        finally
        {
            if (File.Exists(izvan)) File.Delete(izvan);
        }
    }

    [Fact]
    public async Task ObrisiAsync_ne_dira_susjednu_mapu_istog_prefiksa()
    {
        // Mapa "<wwwroot>-backup" pocinje istim nizom znakova kao i sam wwwroot,
        // pa bi je usporedba bez zavrsnog separatora prihvatila kao da je unutra.
        var susjedna = _wwwroot + "-backup";
        Directory.CreateDirectory(susjedna);

        var tuda = Path.Combine(susjedna, "tajna.txt");
        await File.WriteAllTextAsync(tuda, "ne diraj");

        try
        {
            var naziv = Path.GetFileName(susjedna);
            await _pohrana.ObrisiAsync($"/../{naziv}/tajna.txt");

            Assert.True(File.Exists(tuda));
        }
        finally
        {
            if (Directory.Exists(susjedna)) Directory.Delete(susjedna, recursive: true);
        }
    }

    public void Dispose()
    {
        if (Directory.Exists(_wwwroot)) Directory.Delete(_wwwroot, recursive: true);
    }
}
