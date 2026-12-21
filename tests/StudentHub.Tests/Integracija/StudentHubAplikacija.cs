using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using StudentHub.Web.Data;

namespace StudentHub.Tests.Integracija;

/// <summary>
/// Cijela aplikacija podignuta u memoriji za integracijske testove (TIM4-205).
///
/// Za razliku od jedinicnih testova, ovdje <b>nema mockova</b>: rade pravi kontroleri,
/// pravi servisi, prava pravila, prava EF Core baza i pravi cjevovod zahtjeva
/// (usmjeravanje, prijavni cookie, antiforgery token, Razor pogledi).
///
/// Jedino sto se mijenja je gdje su podaci:
/// - baza je vlastita SQLite datoteka u privremenoj mapi, pa testovi ne diraju studenthub.db
/// - wwwroot je privremena mapa, pa uploadane datoteke ne zavrse u repozitoriju
///
/// Migracije i seed podatke pokrece sam Program.cs pri podizanju, isto kao u stvarnom radu.
/// </summary>
public class StudentHubAplikacija : WebApplicationFactory<Program>
{
    private readonly string _radnaMapa;
    private readonly string _bazaPutanja;
    private readonly string _wwwroot;

    /// <summary>Demo korisnici iz seed podataka (SeedData.cs).</summary>
    public const string AninEmail = "ana@algebra.hr";
    public const string IvanovEmail = "ivan@algebra.hr";
    public const string DemoLozinka = "Test123!";

    public StudentHubAplikacija()
    {
        _radnaMapa = Path.Combine(Path.GetTempPath(), "studenthub-integracija", Guid.NewGuid().ToString("N"));
        _bazaPutanja = Path.Combine(_radnaMapa, "test.db");
        _wwwroot = Path.Combine(_radnaMapa, "wwwroot");

        Directory.CreateDirectory(_wwwroot);
    }

    /// <summary>Mapa koja u testovima glumi wwwroot; tu zavrsavaju uploadane datoteke.</summary>
    public string WwwRoot => _wwwroot;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Development: bez HTTPS preusmjeravanja i HSTS-a, pa testni klijent moze na obicni http
        builder.UseEnvironment("Development");
        builder.UseWebRoot(_wwwroot);
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_bazaPutanja}");
    }

    /// <summary>Klijent koji ne slijedi preusmjeravanja, da se u testu moze provjeriti kamo salju.</summary>
    public HttpClient StvoriKlijenta() =>
        CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    /// <summary>Klijent prijavljen kao zadani korisnik, kroz pravi obrazac za prijavu.</summary>
    public async Task<HttpClient> PrijavljenKlijentAsync(string email = AninEmail, string lozinka = DemoLozinka)
    {
        var klijent = StvoriKlijenta();

        var token = await TokenAsync(klijent, "/Racun/Prijava");
        var odgovor = await klijent.PostAsync("/Racun/Prijava", Obrazac(new()
        {
            ["Email"] = email,
            ["Lozinka"] = lozinka,
            ["__RequestVerificationToken"] = token
        }));

        if (odgovor.StatusCode != System.Net.HttpStatusCode.Found)
            throw new InvalidOperationException(
                $"Prijava korisnika {email} nije uspjela, odgovor je bio {(int)odgovor.StatusCode}.");

        return klijent;
    }

    /// <summary>Dohvaca stranicu i iz nje cita antiforgery token skrivenog polja obrasca.</summary>
    public static async Task<string> TokenAsync(HttpClient klijent, string putanja)
    {
        var html = await klijent.GetStringAsync(putanja);
        return TokenIzHtmla(html, putanja);
    }

    /// <summary>Isto, ali iz vec procitanog HTML-a.</summary>
    public static string TokenIzHtmla(string html, string opisIzvora = "stranica")
    {
        var pogodak = Regex.Match(html, @"name=""__RequestVerificationToken""[^>]*?value=""([^""]+)""");

        if (!pogodak.Success)
            throw new InvalidOperationException($"Na stranici {opisIzvora} nema antiforgery tokena.");

        return pogodak.Groups[1].Value;
    }

    /// <summary>Obicni obrazac (application/x-www-form-urlencoded).</summary>
    public static FormUrlEncodedContent Obrazac(Dictionary<string, string> polja) => new(polja);

    /// <summary>
    /// Radi nesto izravno nad bazom aplikacije, da test moze provjeriti stvarno stanje
    /// nakon zahtjeva, a ne samo ono sto je kontroler vratio.
    /// </summary>
    public async Task<T> UBaziAsync<T>(Func<StudentHubDbContext, Task<T>> sto)
    {
        using var opseg = Services.CreateScope();
        var db = opseg.ServiceProvider.GetRequiredService<StudentHubDbContext>();
        return await sto(db);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing) return;

        try
        {
            if (Directory.Exists(_radnaMapa)) Directory.Delete(_radnaMapa, recursive: true);
        }
        catch (IOException)
        {
            // SQLite ponekad jos drzi datoteku; privremena mapa nije nasa briga dalje od ovoga
        }
    }
}
