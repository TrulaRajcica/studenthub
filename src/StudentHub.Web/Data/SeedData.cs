using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Models;
using StudentHub.Web.Services;

namespace StudentHub.Web.Data;

public static class SeedData
{
    // Demo lozinka iz README-a; u bazi se nikad ne pohranjuje kao tekst, samo kao bcrypt hash.
    private const string DemoLozinka = "Test123!";

    public static void Pokreni(StudentHubDbContext db)
    {
        if (db.Korisnici.Any()) return;   // seed ide samo u praznu bazu

        var ana    = new Korisnik { Ime = "Ana",  Prezime = "Marić",   Email = "ana@algebra.hr",   LozinkaHash = Lozinka.Hash(DemoLozinka) };
        var ivan   = new Korisnik { Ime = "Ivan", Prezime = "Novak",   Email = "ivan@algebra.hr",  LozinkaHash = Lozinka.Hash(DemoLozinka) };
        var admin  = new Korisnik { Ime = "Admin", Prezime = "Sustav", Email = "admin@algebra.hr", LozinkaHash = Lozinka.Hash(DemoLozinka),
                                    Uloga = UlogaKorisnika.Administrator };
        db.Korisnici.AddRange(ana, ivan, admin);

        var web  = new Kategorija { Naziv = "Web aplikacija" };
        var mob  = new Kategorija { Naziv = "Mobilna aplikacija" };
        var data = new Kategorija { Naziv = "Obrada podataka" };
        db.Kategorije.AddRange(web, mob, data);

        var tagovi = new[] { "Java", "C#", "React", "Python", "SQL", "Flutter" }
                        .Select(n => new Tag { Naziv = n }).ToArray();
        db.Tagovi.AddRange(tagovi);

        var tehnologije = new[] { "ASP.NET Core", "Entity Framework", "SQLite", "React", "Flutter", "Pandas" }
                        .Select(n => new Tehnologija { Naziv = n }).ToArray();
        db.Tehnologije.AddRange(tehnologije);

        var vjestine = new[] { "Backend", "Frontend", "Baze podataka", "UI dizajn",
                               "Mobilne aplikacije", "DevOps", "Testiranje", "Analiza podataka", "Sigurnost" }
                        .Select(n => new Vjestina { Naziv = n }).ToArray();
        db.Vjestine.AddRange(vjestine);

        // vjestine korisnika (TIM4-59): Ana ima dvije, Ivan nijednu - da se vidi i upozorenje o preporukama
        db.KorisnikVjestine.AddRange(
            new KorisnikVjestina { Korisnik = ana, Vjestina = vjestine[0] },
            new KorisnikVjestina { Korisnik = ana, Vjestina = vjestine[2] });
        db.SaveChanges();

        var projekti = new[]
        {
            new Projekt { Naziv = "Sustav za rezervaciju dvorana", Opis = "Web aplikacija za rezervaciju predavaonica na fakultetu.", Vlasnik = ana,  Kategorija = web,  JeObjavljen = true,  Status = StatusProjekta.Zavrsen, BrojPregleda = 1284, DatumObjave = DateTime.UtcNow.AddDays(-30) },
            new Projekt { Naziv = "Mobilna aplikacija za učenje", Opis = "Kartice za učenje stranih jezika s ponavljanjem u razmacima.", Vlasnik = ivan, Kategorija = mob,  JeObjavljen = true,  Status = StatusProjekta.UIzradi, BrojPregleda = 842,  DatumObjave = DateTime.UtcNow.AddDays(-21) },
            new Projekt { Naziv = "Analiza prometnih podataka",   Opis = "Obrada i vizualizacija podataka o gustoći prometa u gradu.",  Vlasnik = ana,  Kategorija = data, JeObjavljen = true,  Status = StatusProjekta.Zavrsen, BrojPregleda = 503,  DatumObjave = DateTime.UtcNow.AddDays(-14) },
            new Projekt { Naziv = "Generator rasporeda ispita",   Opis = "Algoritam koji raspoređuje ispite bez preklapanja.",          Vlasnik = ivan, Kategorija = web,  JeObjavljen = true,  Status = StatusProjekta.UIzradi, BrojPregleda = 219,  DatumObjave = DateTime.UtcNow.AddDays(-7) },
            new Projekt { Naziv = "Web shop za rukotvorine",      Opis = "Trgovina s košaricom i pregledom narudžbi.",                  Vlasnik = ana,  Kategorija = web,  JeObjavljen = true,  Status = StatusProjekta.Arhiviran, BrojPregleda = 97, DatumObjave = DateTime.UtcNow.AddDays(-60) },
            new Projekt { Naziv = "Prototip chat aplikacije",     Opis = "Skica aplikacije za razmjenu poruka u stvarnom vremenu.",     Vlasnik = ivan, Kategorija = mob,  JeObjavljen = false, Status = StatusProjekta.UIzradi },
        };
        db.Projekti.AddRange(projekti);
        db.SaveChanges();

        // tehnologije projekta (TIM4-143): 0 ASP.NET Core, 1 EF, 2 SQLite, 3 React, 4 Flutter, 5 Pandas
        var tehVeze = new (int Projekt, int[] Teh)[]
        {
            (0, new[] { 0, 1, 2 }),
            (1, new[] { 4 }),
            (2, new[] { 5 }),
            (3, new[] { 0, 1 }),
            (4, new[] { 3, 0 }),
            (5, new[] { 4 }),
        };
        foreach (var v in tehVeze)
            foreach (var t in v.Teh)
                db.ProjektTehnologije.Add(new ProjektTehnologija { Projekt = projekti[v.Projekt], Tehnologija = tehnologije[t] });

        // demonstracijski materijali (TIM4-143)
        var materijali = new (int Projekt, TipMaterijala Tip, string Url, string? Naziv)[]
        {
            (0, TipMaterijala.Slika,        "/materijali/rezervacije-pocetna.png", "pocetna-stranica.png"),
            (0, TipMaterijala.Repozitorij,  "https://github.com/primjer/rezervacije", null),
            (1, TipMaterijala.Video,        "/materijali/ucenje-demo.mp4",          "demo-snimka.mp4"),
            (2, TipMaterijala.Pdf,          "/materijali/analiza-prometa.pdf",      "dokumentacija.pdf"),
            (2, TipMaterijala.Slika,        "/materijali/analiza-graf.png",         "vizualizacija.png"),
            (3, TipMaterijala.Repozitorij,  "https://github.com/primjer/raspored",  null),
            (4, TipMaterijala.Slika,        "/materijali/webshop-kosarica.png",     "kosarica.png"),
        };
        var redoslijed = new Dictionary<int,int>();
        foreach (var m in materijali)
        {
            redoslijed[m.Projekt] = redoslijed.GetValueOrDefault(m.Projekt) + 1;
            db.Materijali.Add(new DemoMaterijal
            {
                Projekt = projekti[m.Projekt], Tip = m.Tip, Url = m.Url,
                NazivDatoteke = m.Naziv, Redoslijed = redoslijed[m.Projekt]
            });
        }

        // povezivanje projekata s tagovima (tagovi: 0 Java, 1 C#, 2 React, 3 Python, 4 SQL, 5 Flutter)
        var veze = new (int Projekt, int[] Tagovi)[]
        {
            (0, new[] { 0, 4 }),
            (1, new[] { 5 }),
            (2, new[] { 3, 4 }),
            (3, new[] { 1 }),
            (4, new[] { 2, 1 }),
            (5, new[] { 5 }),
        };
        foreach (var v in veze)
            foreach (var t in v.Tagovi)
                db.ProjektTagovi.Add(new ProjektTag { Projekt = projekti[v.Projekt], Tag = tagovi[t] });
        db.SaveChanges();

        var komentari = new (int Projekt, Korisnik Autor, string Tekst, int Ocjena)[]
        {
            (0, ivan,  "Jako koristan projekt, sučelje je pregledno.", 5),
            (0, admin, "Dobro riješeno, nedostaje potvrda rezervacije mailom.", 4),
            (1, ana,   "Sviđa mi se ideja, ponavljanje u razmacima stvarno pomaže.", 5),
            (1, admin, "Aplikacija je spora pri učitavanju većih setova kartica.", 3),
            (2, ivan,  "Vizualizacije su jasne, podaci dobro odabrani.", 5),
            (2, admin, "Nedostaje opis izvora podataka.", 4),
            (3, ana,   "Algoritam radi, ali bi trebao podržati i dvorane.", 4),
            (3, admin, "Solidno za prvu verziju.", 3),
            (4, ivan,  "Košarica radi, dizajn bi mogao biti dotjeraniji.", 3),
            (4, ana,   "Dobra vježba, ali projekt je arhiviran prerano.", 4),
        };

        foreach (var k in komentari)
            db.Feedbackovi.Add(new Feedback
            {
                Projekt = projekti[k.Projekt], Autor = k.Autor,
                Komentar = k.Tekst, Ocjena = k.Ocjena,
                DatumKreiranja = DateTime.UtcNow.AddDays(-Random.Shared.Next(1, 20))
            });
        db.SaveChanges();

        // izracun prosjecne ocjene
        foreach (var p in db.Projekti.Include(x => x.Feedbackovi))
        {
            if (p.Feedbackovi.Count == 0) continue;
            p.BrojOcjena = p.Feedbackovi.Count;
            p.ProsjecnaOcjena = Math.Round((decimal)p.Feedbackovi.Average(f => f.Ocjena), 2);
        }
        db.SaveChanges();
    }
}
