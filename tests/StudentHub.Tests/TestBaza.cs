using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;
using StudentHub.Web.Models;
using StudentHub.Web.Services.Feedback;
using StudentHub.Web.Services.Feedback.Pravila;

namespace StudentHub.Tests;

/// <summary>
/// Baza za jedan test: SQLite u memoriji, pa svaki test pocinje od istog stanja
/// i ne dira datoteku studenthub.db ni druge testove.
///
/// Veza se mora drzati otvorenom - cim se zatvori, SQLite baci bazu iz memorije.
/// </summary>
public sealed class TestBaza : IDisposable
{
    private readonly SqliteConnection _veza;

    public StudentHubDbContext Db { get; }

    /// <summary>Ana je vlasnica projekta, Ivan i Admin su tudi korisnici.</summary>
    public Korisnik Ana { get; }
    public Korisnik Ivan { get; }
    public Korisnik Admin { get; }

    /// <summary>Objavljeni projekt bez ijedne ocjene, vlasnica je Ana.</summary>
    public Projekt Projekt { get; }

    /// <summary>Neobjavljeni projekt (skica), vlasnica je Ana.</summary>
    public Projekt Skica { get; }

    /// <summary>Objavljen, ali soft-obrisan projekt, vlasnica je Ana.</summary>
    public Projekt Obrisan { get; }

    public TestBaza()
    {
        _veza = new SqliteConnection("DataSource=:memory:");
        _veza.Open();

        var opcije = new DbContextOptionsBuilder<StudentHubDbContext>()
            .UseSqlite(_veza)
            .Options;

        Db = new StudentHubDbContext(opcije);
        Db.Database.EnsureCreated();

        Ana   = new Korisnik { Ime = "Ana",   Prezime = "Marić", Email = "ana@test.hr",   LozinkaHash = "x" };
        Ivan  = new Korisnik { Ime = "Ivan",  Prezime = "Novak", Email = "ivan@test.hr",  LozinkaHash = "x" };
        Admin = new Korisnik { Ime = "Admin", Prezime = "Sustav", Email = "admin@test.hr", LozinkaHash = "x" };
        Db.Korisnici.AddRange(Ana, Ivan, Admin);

        var kategorija = new Kategorija { Naziv = "Web aplikacija" };
        Db.Kategorije.Add(kategorija);

        Projekt = new Projekt
        {
            Naziv = "Testni projekt", Opis = "Opis", Vlasnik = Ana, Kategorija = kategorija,
            JeObjavljen = true, DatumObjave = DateTime.UtcNow.AddDays(-1)
        };
        Skica = new Projekt
        {
            Naziv = "Skica", Opis = "Opis", Vlasnik = Ana, Kategorija = kategorija,
            JeObjavljen = false
        };
        Obrisan = new Projekt
        {
            Naziv = "Obrisani projekt", Opis = "Opis", Vlasnik = Ana, Kategorija = kategorija,
            JeObjavljen = true, JeObrisan = true, DatumObjave = DateTime.UtcNow.AddDays(-2)
        };
        Db.Projekti.AddRange(Projekt, Skica, Obrisan);

        Db.SaveChanges();
    }

    // --- servisi pod testom ---
    // Servisi primaju sve ovisnosti kroz konstruktor (DIP), pa se u testu sastavljaju rucno,
    // bez podizanja cijele aplikacije i bez DI spremnika.

    public IProsjekProjekta Prosjek() => new ProsjekServis(Db);

    public IFeedbackCitanje Citanje() => new FeedbackCitanjeServis(Db);

    /// <summary>Servis pisanja s punim skupom pravila, istim kao u Program.cs.</summary>
    public IFeedbackPisanje Pisanje() => new FeedbackPisanjeServis(
        Db,
        Prosjek(),
        new IPraviloFeedbacka[]
        {
            new KomentarJeObavezan(),
            new OcjenaJeOdJedanDoPet(),
            new ProjektMoraPrimatiFeedback(),
            new JedanFeedbackPoKorisniku()
        },
        new IPraviloIzmjene[]
        {
            new SamoAutorSmijeMijenjati(),
            new ObrisanSeViseNeDira()
        });

    /// <summary>Servis pisanja bez ijednog pravila - pokazuje da servis ne ovisi o njima.</summary>
    public IFeedbackPisanje PisanjeBezPravila() => new FeedbackPisanjeServis(
        Db, Prosjek(), Array.Empty<IPraviloFeedbacka>(), Array.Empty<IPraviloIzmjene>());

    /// <summary>Id zadnje objavljenog feedbacka na testnom projektu.</summary>
    public async Task<int> ZadnjiFeedbackIdAsync() =>
        await Db.Feedbackovi.OrderByDescending(f => f.Id).Select(f => f.Id).FirstAsync();

    /// <summary>Upisuje feedback izravno u bazu, bez prolaska kroz servis.</summary>
    public void DodajFeedback(Korisnik autor, int ocjena, string komentar = "Postojeci komentar")
    {
        Db.Feedbackovi.Add(new Feedback
        {
            ProjektId = Projekt.Id, AutorId = autor.Id,
            Ocjena = ocjena, Komentar = komentar
        });
        Db.SaveChanges();
    }

    public void Dispose()
    {
        Db.Dispose();
        _veza.Dispose();
    }
}
