using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Services;
using StudentHub.Web.Services.Projekti;
using StudentHub.Web.Services.Projekti.Pravila;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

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

// --- feedback na projektima (TIM4-41, TIM4-187) ---
builder.Services.AddScoped<FeedbackServis>();

// --- prijava (TIM4-137) ---
// Tko je trenutno prijavljen: ITrenutniKorisnik cita korisnika iz prijavnog cookieja
// (zamijenilo privremenu implementaciju koja je korisnika cuvala u sessionu).
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITrenutniKorisnik, ClaimsTrenutniKorisnik>();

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

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();   // u razvoju ostaje cisti http na portu 5080
}
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();   // mora biti prije UseAuthorization: prvo utvrdi tko je korisnik, pa tek onda smije li nesto
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
