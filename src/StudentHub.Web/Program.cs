using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Services;
using StudentHub.Web.Services.Feedback;
using StudentHub.Web.Services.Feedback.Obavijesti;
using StudentHub.Web.Services.Feedback.Pravila;
using StudentHub.Web.Services.Projekti;
using StudentHub.Web.Services.Projekti.Pravila;
using StudentHub.Web.Services.Projekti.Materijali;
using StudentHub.Web.Services.Projekti.Status;
using StudentHub.Web.Services.Projekti.Uredivanje;
using StudentHub.Web.Services.Projekti.Uredivanje.Obavijesti;
using StudentHub.Web.Services.Projekti.Uredivanje.Pravila;
using StudentHub.Web.Services.Pohrana;
using StudentHub.Web.Services.Profil;
using StudentHub.Web.Services.Profil.Privatnost;
using StudentHub.Web.Services.Profil.Privatnost.Strategije;
using StudentHub.Web.Services.Racun;
using StudentHub.Web.Services.Oglasi;
using StudentHub.Web.Services.Oglasi.Pravila;
using StudentHub.Web.Services.Suradnja.Ponude;
using StudentHub.Web.Services.Suradnja.Ponude.Obavijesti;
using StudentHub.Web.Services.Suradnja.Ponude.Pravila;
using StudentHub.Web.Services.Vjestine;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

// Posluzitelj (Render, Azure, Railway...) zada port kroz varijablu PORT.
// Lokalno te varijable nema, pa ostaje port iz launchSettings.json (5080).
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
    builder.WebHost.UseUrls($"http://*:{port}");

builder.Services.AddControllersWithViews();

// Iza proxyja (TLS zavrsava na posluzitelju, do nas stize obicni http) moramo
// vjerovati zaglavljima X-Forwarded-*, inace aplikacija misli da je zahtjev
// dosao preko http-a i UseHttpsRedirection ga vrti u krug.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownIPNetworks.Clear();  // proxy je unutar mreze pruzatelja usluge, adresa nam nije poznata unaprijed
    o.KnownProxies.Clear();
});

// SQLite - baza je obicna datoteka pokraj aplikacije, ne treba instalacija
var conn = builder.Configuration.GetConnectionString("Default")
           ?? "Data Source=studenthub.db";
builder.Services.AddDbContext<StudentHubDbContext>(o => o.UseSqlite(conn));

// --- projekti (TIM4-7) ---
// Pravila se registriraju kao kolekcija: novo pravilo = nova klasa + jedan redak ovdje,
// ProjektServis se ne mijenja (OCP).
builder.Services.AddScoped<IPraviloProjekta, NazivJeObavezan>();
builder.Services.AddScoped<IPraviloProjekta, OpisJeObavezan>();
builder.Services.AddScoped<IPraviloProjekta, KategorijaMoraPostojati>();
builder.Services.AddScoped<IPraviloProjekta, NazivJeJedinstvenPoVlasniku>();

builder.Services.AddScoped<ProjektServis>();
builder.Services.AddScoped<IProjektCitanje>(sp => sp.GetRequiredService<ProjektServis>());
builder.Services.AddScoped<IProjektPisanje>(sp => sp.GetRequiredService<ProjektServis>());

// --- zivotni ciklus projekta: status, vidljivost, brisanje (TIM4-63) ---
builder.Services.AddScoped<IPraviloStatusa, StatusMoraBitiPoznat>();
builder.Services.AddScoped<IPraviloStatusa, ArhiviranSeNeVracaUIzradu>();
builder.Services.AddScoped<IUpravljanjeProjektom, UpravljanjeProjektomServis>();

// --- uredivanje projekta (TIM4-55) ---
// Oblikovni obrasci modula 2: Builder (IzmjenaProjekta), Facade (UredivanjeProjektaFasada)
// i Observer (IPretplatnikNaPromjenuProjekta).
builder.Services.AddScoped<IPraviloIzmjeneProjekta, KategorijaIzmjeneMoraPostojati>();
builder.Services.AddScoped<IPraviloIzmjeneProjekta, NoviNazivOstajeJedinstven>();

// Pretplatnici na promjenu projekta. Novi pretplatnik = nova klasa + jedan redak ovdje,
// fasada se ne mijenja (OCP).
builder.Services.AddScoped<IPretplatnikNaPromjenuProjekta, ZapisPromjeneUDnevnik>();
builder.Services.AddScoped<IPretplatnikNaPromjenuProjekta, OsvjeziDatumIzmjene>();

builder.Services.AddScoped<IUredivanjeProjekta, UredivanjeProjektaFasada>();

// --- demonstracijski materijali (TIM4-61) ---
// Pohrana je iza sucelja: lokalni disk danas, cloud sutra, bez izmjene servisa (DIP).
builder.Services.AddScoped<IPohranaDatoteka, LokalnaPohranaDatoteka>();
builder.Services.AddScoped<IPraviloDatoteke, DopusteniFormati>();
builder.Services.AddScoped<IPraviloDatoteke, NajvisePedesetMb>();
builder.Services.AddScoped<IMaterijaliProjekta, MaterijaliServis>();

// --- feedback na projektima (TIM4-41, TIM4-187) ---
// --- feedback na projektima (TIM4-41, TIM4-187, TIM4-144) ---
// Kontroleri i servisi ovise samo o suceljima; konkretne klase su poznate samo ovdje (DIP).
builder.Services.AddScoped<IProsjekProjekta, ProsjekServis>();
builder.Services.AddScoped<IFeedbackCitanje, FeedbackCitanjeServis>();
builder.Services.AddScoped<IFeedbackPisanje, FeedbackPisanjeServis>();

// Pravila objave feedbacka. Novo pravilo = nova klasa + jedan redak ovdje (OCP).
builder.Services.AddScoped<IPraviloFeedbacka, KomentarJeObavezan>();
builder.Services.AddScoped<IPraviloFeedbacka, OcjenaJeOdJedanDoPet>();
builder.Services.AddScoped<IPraviloFeedbacka, ProjektMoraPrimatiFeedback>();
builder.Services.AddScoped<IPraviloFeedbacka, JedanFeedbackPoKorisniku>();

// Pravila izmjene i brisanja vlastitog komentara (TIM4-144).
builder.Services.AddScoped<IPraviloIzmjene, SamoAutorSmijeMijenjati>();
builder.Services.AddScoped<IPraviloIzmjene, ObrisanSeViseNeDira>();

// --- odgovori na feedback (TIM4-46) ---
builder.Services.AddScoped<IOdgovoriPisanje, OdgovoriPisanjeServis>();

// Obavijest autoru komentara. Danas e-mail; drugi kanal = nova klasa i ovaj jedan redak (OCP).
builder.Services.AddScoped<IObavijestOOdgovoru, EmailObavijestOOdgovoru>();

builder.Services.AddScoped<IPraviloOdgovora, TekstOdgovoraJeObavezan>();
builder.Services.AddScoped<IPraviloOdgovora, FeedbackMoraPrimatiOdgovore>();
builder.Services.AddScoped<IPraviloBrisanjaOdgovora, SamoAutorBriseOdgovor>();
builder.Services.AddScoped<IPraviloBrisanjaOdgovora, ObrisanOdgovorSeViseNeDira>();

// --- prijava (TIM4-137) ---
// Tko je trenutno prijavljen: ITrenutniKorisnik cita korisnika iz prijavnog cookieja
// (zamijenilo privremenu implementaciju koja je korisnika cuvala u sessionu).
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITrenutniKorisnik, ClaimsTrenutniKorisnik>();
// Otvaranje, osvjezavanje i zatvaranje sesije: kontroleri ne znaju da je sesija cookie (DIP).
builder.Services.AddScoped<ISesijaKorisnika, CookieSesijaKorisnika>();

// --- racun: registracija, prijava i obnova lozinke (TIM4-5, TIM4-137, TIM4-188) ---
// Kontroleri ovise o uskim suceljima; baza, hashiranje, e-mail i sat dolaze izvana (DIP).
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IHashLozinke, BcryptHashLozinke>();
builder.Services.AddSingleton<IGeneratorTokena, SigurniGeneratorTokena>();

// Pravila jacine lozinke su kolekcija: novo pravilo = nova klasa + jedan redak ovdje (OCP).
// Isti skup vrijedi za registraciju i za obnovu lozinke.
builder.Services.AddScoped<IPraviloLozinke, NajmanjeOsamZnakova>();
builder.Services.AddScoped<IPraviloLozinke, BarJedanBroj>();
builder.Services.AddScoped<IPraviloLozinke, BarJednoVelikoSlovo>();
builder.Services.AddScoped<IPraviloLozinke, NajviseSedamdesetDvaBajta>();
builder.Services.AddScoped<IProvjeraLozinke, ProvjeraLozinke>();

builder.Services.AddScoped<IRegistracija, RegistracijaServis>();
builder.Services.AddScoped<IAutentifikacija, AutentifikacijaServis>();

builder.Services.Configure<ObnovaLozinkeOpcije>(builder.Configuration.GetSection("Obnova"));
builder.Services.AddScoped<IZahtjevZaObnovu, ZahtjevZaObnovuServis>();
builder.Services.AddScoped<IPostavljanjeNoveLozinke, NovaLozinkaServis>();

// E-mail: stvarni SMTP kad je podesen (Email:Smtp:Host), inace se poruka zapisuje u log.
// Obje implementacije drze isti ugovor (LSP), pa ZahtjevZaObnovuServis ne zna koja je u upotrebi.
builder.Services.Configure<SmtpOpcije>(builder.Configuration.GetSection("Email:Smtp"));
if (!string.IsNullOrWhiteSpace(builder.Configuration["Email:Smtp:Host"]))
    builder.Services.AddScoped<IEmailPosiljatelj, SmtpEmailPosiljatelj>();
else
    builder.Services.AddScoped<IEmailPosiljatelj, DnevnikEmailPosiljatelj>();

// --- profil: osobni podaci i profilna slika (TIM4-6) ---
// Tri uska sucelja, tri servisa: citanje, uredivanje podataka i slika (ISP, SRP).
builder.Services.AddScoped<IProfilCitanje, ProfilServis>();
builder.Services.AddScoped<IUredivanjeProfila, UredivanjeProfilaServis>();
// Ogranicenja slike su kolekcija pravila: novo ogranicenje = nova klasa + jedan redak ovdje,
// ProfilnaSlikaServis se ne mijenja (OCP). Pohrana je ista apstrakcija kao za materijale (DIP).
builder.Services.AddScoped<IPraviloSlike, DopusteniFormatiSlike>();
builder.Services.AddScoped<IPraviloSlike, NajviseDvaMbSlike>();
builder.Services.AddScoped<IPraviloSlike, SadrzajOdgovaraSlici>();
builder.Services.AddScoped<IProfilnaSlika, ProfilnaSlikaServis>();

// --- privatnost i vidljivost profila (TIM4-138) ---
// Singleton: katalog razina je nepromjenjiv i cita se na vise mjesta, pa ga cijela aplikacija dijeli.
builder.Services.AddSingleton<IKatalogRazinaVidljivosti, KatalogRazinaVidljivosti>();
// Strategy: po jedna klasa po razini. Nova razina = nova klasa + jedan redak ovdje (OCP).
builder.Services.AddSingleton<IStrategijaVidljivosti, SviVide>();
builder.Services.AddSingleton<IStrategijaVidljivosti, SamoPrijavljeni>();
builder.Services.AddSingleton<IStrategijaVidljivosti, SamoSuradnici>();
builder.Services.AddSingleton<IStrategijaVidljivosti, Nitko>();
builder.Services.AddSingleton<IProvjeraVidljivosti, ProvjeraVidljivosti>();
// Decorator se ne registrira: omotace slaze SastavljacPrikaza po postavkama svakog profila.
builder.Services.AddScoped<IProvjeraSuradnje, ProvjeraSuradnje>();
builder.Services.AddScoped<ISastavljacPrikaza, SastavljacPrikaza>();
builder.Services.AddScoped<IPostavkePrivatnosti, PostavkePrivatnostiServis>();
builder.Services.AddScoped<IPregledProfila, PregledProfilaServis>();
builder.Services.AddScoped<IPretragaKorisnika, PretragaKorisnikaServis>();

// --- vjestine korisnika (TIM4-59, TIM4-72) ---
// Popis vjestina je zajednicki za profil i oglase, zato je iza vlastitog sucelja (ISP).
builder.Services.AddScoped<IKatalogVjestina, KatalogVjestinaServis>();

// --- oglasi za suradnike (TIM4-52) ---
// Kontroler ovisi samo o suceljima; konkretne klase poznate su samo ovdje (DIP).
builder.Services.AddScoped<IOglasiCitanje, OglasiCitanjeServis>();
builder.Services.AddScoped<IOglasiPisanje, OglasiPisanjeServis>();

// Pravila objave oglasa. Novo pravilo = nova klasa + jedan redak ovdje (OCP).
builder.Services.AddScoped<IPraviloOglasa, NazivUlogeJeObavezan>();
builder.Services.AddScoped<IPraviloOglasa, OpisUlogeJeObavezan>();
builder.Services.AddScoped<IPraviloOglasa, BrojMjestaJeRazuman>();
builder.Services.AddScoped<IPraviloOglasa, BaremJednaTrazenaVjestina>();
builder.Services.AddScoped<IPraviloOglasa, TrazeneVjestineMorajuPostojati>();
builder.Services.AddScoped<IPraviloOglasa, SamoVlasnikObjavljenogProjekta>();

// --- ponude za suradnju (TIM4-68) ---
// Oblikovni obrasci modula 3: Factory Method (ObavjestavacVlasnika),
// Adapter (EmailKanalAdapter) i Template Method (ObradaPonude).
builder.Services.AddScoped<IPonudeCitanje, PonudeCitanjeServis>();

// Dva podrazreda istog kostura (Template Method). Kontroler zove PosaljiAsync i PovuciAsync,
// a redoslijed koraka zivi samo u ObradaPonude.
builder.Services.AddScoped<SlanjePonude>();
builder.Services.AddScoped<PovlacenjePonude>();

// Factory Method: ovaj redak bira kanal obavijesti za cijelu aplikaciju.
// Zamjena na DnevnikObavjestavacVlasnika ne trazi nijednu drugu izmjenu.
builder.Services.AddScoped<ObavjestavacVlasnika, EmailObavjestavacVlasnika>();

// Pravila slanja. Novo pravilo = nova klasa + jedan redak ovdje (OCP).
builder.Services.AddScoped<IPraviloSlanja, PorukaJeObavezna>();
builder.Services.AddScoped<IPraviloSlanja, OglasMoraBitiOtvoren>();
builder.Services.AddScoped<IPraviloSlanja, NeMozeNaVlastitiProjekt>();
builder.Services.AddScoped<IPraviloSlanja, ClanTimaNeSaljePonudu>();
builder.Services.AddScoped<IPraviloSlanja, JednaAktivnaPonudaPoOglasu>();

// Pravila povlacenja su zasebna kolekcija: rade s postojecom ponudom, ne s oglasom (ISP).
builder.Services.AddScoped<IPraviloPovlacenja, SamoKandidatPovlaciSvoju>();
builder.Services.AddScoped<IPraviloPovlacenja, PovlaciSeSamoPonudaNaCekanju>();
// Pravila odabira su kolekcija: novo pravilo = nova klasa + jedan redak ovdje (OCP).
builder.Services.AddScoped<IPraviloOdabiraVjestina, SveVjestineMorajuPostojati>();
// Jedan servis, dva uska sucelja (isti obrazac kao ProjektServis): citanje i uredivanje.
builder.Services.AddScoped<VjestineKorisnikaServis>();
builder.Services.AddScoped<IVjestineKorisnikaCitanje>(sp => sp.GetRequiredService<VjestineKorisnikaServis>());
builder.Services.AddScoped<IVjestineKorisnikaUredivanje>(sp => sp.GetRequiredService<VjestineKorisnikaServis>());

// Prijava putem cookieja: nakon uspjesne prijave preglednik dobiva sifrirani cookie s podacima o korisniku
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Racun/Prijava";            // kamo se salje neprijavljeni korisnik na zasticenoj stranici
        o.Cookie.Name = "StudentHub.Auth";
        o.Cookie.HttpOnly = true;                  // JavaScript ne moze procitati cookie
        o.Cookie.SameSite = SameSiteMode.Lax;      // cookie se ne salje uz zahtjeve s tudih stranica (osim obicnih linkova)
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;  // u razvoju je http, u produkciji https

        // Istek sesije nakon 30 minuta NEAKTIVNOSTI (TIM4-149)
        o.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        o.SlidingExpiration = true;
        // Zadano se cookie produljuje tek nakon pola roka (15 min), pa bi stvarna neaktivnost mogla biti
        // izmedu 15 i 30 minuta. Zato produljujemo pri svakom zahtjevu: svaki zahtjev ponovno otvara 30 min.
        o.Events.OnValidatePrincipal = context =>
        {
            context.ShouldRenew = true;
            return Task.CompletedTask;
        };
    });

var app = builder.Build();

// migracije i seed pri svakom pokretanju - "baza jednom naredbom"
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<StudentHubDbContext>();
    db.Database.Migrate();
    SeedData.Pokreni(db);
}

// Mora biti prije svega ostalog: tek nakon ovoga Request.IsHttps govori istinu.
app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();   // u razvoju ostaje cisti http na portu 5080
}
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();   // mora biti prije UseAuthorization: prvo utvrdi tko je korisnik, pa tek onda smije li nesto
// TIM4-61: prevelik upload presrecemo po zaglavlju Content-Length, prije nego
// se ijedan bajt tijela procita. Tako korisnik dobije jasnu poruku umjesto
// gole greske 400 koju bi web posluzitelj vratio usred slanja.
app.Use(async (ctx, next) =>
{
    const long granicaZahtjeva = 52L * 1024 * 1024;   // 50 MB datoteka + rezerva za ostatak obrasca

    if (HttpMethods.IsPost(ctx.Request.Method) &&
        ctx.Request.Path.StartsWithSegments("/Materijali") &&
        ctx.Request.ContentLength > granicaZahtjeva)
    {
        var dijelovi = ctx.Request.Path.Value!.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var projektId = dijelovi.Length > 2 && int.TryParse(dijelovi[2], out var id) ? id : 0;

        ctx.RequestServices.GetRequiredService<ITempDataDictionaryFactory>()
           .GetTempData(ctx)["Greska"] = "Datoteka je prevelika. Dopušteno je najviše 50 MB po datoteci.";

        ctx.Response.Redirect(projektId > 0 ? $"/Materijali/Projekt/{projektId}" : "/Projekti/MojiProjekti");
        return;
    }

    await next();
});

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

/// <summary>
/// Vidljiv ulaz u aplikaciju za integracijske testove (TIM4-205).
/// WebApplicationFactory&lt;Program&gt; podize ovu istu aplikaciju, sa svim pravim servisima,
/// pa testovi prolaze kroz stvarni cjevovod: usmjeravanje, prijavu, kontrolere i bazu.
/// </summary>
public partial class Program { }
