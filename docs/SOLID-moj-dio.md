# Primjena SOLID principa — Bruno Bebek (modul 2: Projekti)

Sprint 2 — priče TIM4-7 (unos projekta), TIM4-61 (demonstracijski materijali)
i TIM4-63 (status i brisanje projekta).

Sve priče su postojeće priče iz backloga; SOLID nije dodan kao zaseban zadatak,
nego je način na koji su te tri priče implementirane.

## Pregled

| Princip | Gdje u mom dijelu koda |
|---|---|
| SRP — jedna odgovornost | `ProjektServis`, `MaterijaliServis`, `UpravljanjeProjektomServis` |
| OCP — otvoreno za proširenje, zatvoreno za izmjenu | `IPraviloProjekta`, `IPraviloDatoteke`, `IPraviloStatusa` |
| LSP — zamjenjivost implementacija | sva pravila iza istog sučelja, `IPohranaDatoteka` |
| ISP — mala, namjenska sučelja | `IProjektCitanje` / `IProjektPisanje` / `IUpravljanjeProjektom` / `IMaterijaliProjekta` |
| DIP — ovisnost o apstrakciji | kontroleri ovise o sučeljima; pohrana datoteka iza `IPohranaDatoteka` |

---

## 1. SRP — Single Responsibility Principle

**Princip:** razred ima jedan razlog za promjenu.

### Prije

Cijela poslovna logika projekata bila je u kontroleru. `ProjektiController` je
istovremeno čitao bazu, slagao upite, brojao stranice i birao pogled:

```csharp
public class ProjektiController : Controller
{
    private readonly StudentHubDbContext _db;

    public async Task<IActionResult> Index(int stranica = 1)
    {
        var upit = _db.Projekti
            .AsNoTracking()
            .Where(p => p.JeObjavljen && !p.JeObrisan);

        var ukupno = await upit.CountAsync();
        var projekti = await upit
            .Include(p => p.Vlasnik)
            .Include(p => p.Kategorija)
            .OrderByDescending(p => p.DatumObjave)
            .Skip((stranica - 1) * _poStranici)
            .Take(_poStranici)
            .ToListAsync();

        return View(projekti);
    }
}
```

Takav kontroler ima najmanje tri razloga za promjenu: promjena pravila struke,
promjena načina dohvata iz baze i promjena načina prikaza.

### Poslije

Logika je izašla u servis, a kontroler je ostao tanak:

```csharp
public async Task<IActionResult> Index(int stranica = 1)
{
    var ukupno = await _citanje.BrojObjavljenihAsync();
    var zadnja = Math.Max(1, (int)Math.Ceiling(ukupno / (double)_poStranici));
    if (stranica > zadnja) stranica = zadnja;

    ViewData["Stranica"] = stranica;
    ViewData["ZadnjaStranica"] = zadnja;

    return View(await _citanje.DohvatiObjavljeneAsync(stranica, _poStranici));
}
```

Pravilo „javno je samo ono što je objavljeno i nije obrisano" sada postoji na
jednom mjestu, u servisu:

```csharp
private IQueryable<Projekt> Javni =>
    _db.Projekti.Where(p => p.JeObjavljen && !p.JeObrisan);
```

Zbog toga su i tri priče dobile tri servisa, a ne jedan veliki:

- `ProjektServis` — unos i čitanje projekata (TIM4-7)
- `MaterijaliServis` — demonstracijski materijali (TIM4-61)
- `UpravljanjeProjektomServis` — status, vidljivost i brisanje (TIM4-63)

Unos novog projekta i upravljanje postojećim mijenjaju se iz različitih razloga,
pa su namjerno razdvojeni.

**Što smo dobili:** kad se promijenilo pravilo za soft delete, mijenjao se jedan
upit u jednom razredu, a ne svaka akcija koja dohvaća projekte.

---

## 2. OCP — Open/Closed Principle

**Princip:** ponašanje se proširuje dodavanjem novog koda, a ne prepravljanjem postojećeg.

Validacija nije napisana kao niz `if`-ova u servisu, nego kao kolekcija pravila:

```csharp
public interface IPraviloProjekta
{
    string Polje { get; }
    Task<string?> ProvjeriAsync(NoviProjekt podaci, int vlasnikId, StudentHubDbContext db);
}
```

Servis ne zna koja pravila postoje — samo ih redom pita:

```csharp
public async Task<RezultatProjekta> StvoriAsync(NoviProjekt podaci, int vlasnikId)
{
    foreach (var pravilo in _pravila)
    {
        var greska = await pravilo.ProvjeriAsync(podaci, vlasnikId, _db);
        if (greska is not null)
            return RezultatProjekta.Problem(pravilo.Polje, greska);
    }

    var projekt = new Projekt { /* ... */ };
    _db.Projekti.Add(projekt);
    await _db.SaveChangesAsync();

    return RezultatProjekta.Ok(projekt.Id);
}
```

Dodavanje novog pravila je nova klasa i jedan redak registracije:

```csharp
builder.Services.AddScoped<IPraviloProjekta, NazivJeObavezan>();
builder.Services.AddScoped<IPraviloProjekta, OpisJeObavezan>();
builder.Services.AddScoped<IPraviloProjekta, KategorijaMoraPostojati>();
builder.Services.AddScoped<IPraviloProjekta, NazivJeJedinstvenPoVlasniku>();
```

Isti obrazac ponovljen je još dvaput:

- `IPraviloDatoteke` — `DopusteniFormati`, `NajvisePedesetMb` (TIM4-61)
- `IPraviloStatusa` — `StatusMoraBitiPoznat`, `ArhiviranSeNeVracaUIzradu` (TIM4-63)

Primjer cijelog jednog pravila:

```csharp
/// <summary>
/// Arhiva je završno stanje: arhivirani projekt se ne vraća u izradu, da povijest
/// na platformi ostane točna. Ako autor nastavlja rad, otvara novi projekt.
/// </summary>
public class ArhiviranSeNeVracaUIzradu : IPraviloStatusa
{
    public string? Provjeri(PromjenaStatusa promjena) =>
        promjena.Projekt.Status == StatusProjekta.Arhiviran && promjena.Novi == StatusProjekta.UIzradi
            ? "Arhivirani projekt se ne može vratiti u izradu."
            : null;
}
```

**Što smo dobili:** pravilo o jedinstvenom nazivu dodano je nakon što je servis
već bio gotov i testiran — servis nije bilo potrebno niti otvoriti.

---

## 3. LSP — Liskov Substitution Principle

**Princip:** bilo koja implementacija sučelja mora se moći ubaciti umjesto druge,
a da se ponašanje sustava ne pokvari.

Sva pravila poštuju isti ugovor: **vrati `null` ako je sve u redu, inače poruku
za korisnika.** Nijedno pravilo ne baca iznimku, ne piše u bazu i ne prekida petlju
na svoj način. Zato ih servis može pozivati u petlji, bez ijednog `if`-a o tome
koje je pravilo na redu, i zato se redoslijed pravila može mijenjati bez posljedica.

Isto vrijedi za pohranu datoteka: `LokalnaPohranaDatoteka` vraća javni URL,
a svaka buduća implementacija (npr. cloud pohrana) mora vratiti URL koji se
jednako ponaša — inače bi je zamjena srušila `MaterijaliServis`.

---

## 4. ISP — Interface Segregation Principle

**Princip:** bolje više malih sučelja nego jedno veliko koje nitko ne koristi u cijelosti.

Umjesto jednog `IProjektServis` s desetak metoda, sučelja su podijeljena po
tome tko ih stvarno koristi:

```csharp
public interface IProjektCitanje
{
    Task<int> BrojObjavljenihAsync();
    Task<IReadOnlyList<Projekt>> DohvatiObjavljeneAsync(int stranica, int poStranici);
    Task<Projekt?> DohvatiJavniAsync(int id);
    Task PovecajBrojPregledaAsync(int id);
}

public interface IProjektPisanje
{
    Task<RezultatProjekta> StvoriAsync(NoviProjekt podaci, int vlasnikId);
}

public interface IUpravljanjeProjektom
{
    Task<RezultatProjekta> PromijeniStatusAsync(int projektId, int vlasnikId, StatusProjekta noviStatus);
    Task<RezultatProjekta> PostaviVidljivostAsync(int projektId, int vlasnikId, bool objavljen);
    Task<RezultatProjekta> ObrisiAsync(int projektId, int vlasnikId);
}
```

Javni dio aplikacije traži samo `IProjektCitanje`. Operacije koje smije samo
vlasnik (brisanje, promjena statusa) nisu mu ni dostupne, pa ih ne može slučajno
pozvati. Isto tako su materijali odvojeni u `IMaterijaliProjekta`.

**Što smo dobili:** iz potpisa konstruktora odmah se vidi što koja akcija smije.

---

## 5. DIP — Dependency Inversion Principle

**Princip:** viši sloj ne ovisi o nižem, nego oba ovise o apstrakciji.

### Kontroler

```csharp
public ProjektiController(IProjektCitanje citanje, IProjektPisanje pisanje,
                          IUpravljanjeProjektom upravljanje,
                          FeedbackServis feedback, ITrenutniKorisnik korisnik,
                          StudentHubDbContext db, IConfiguration konfiguracija)
```

Kontroler više ne poznaje `DbContext` za operacije nad projektima — poznaje samo
sučelja. (Ostao je `db` jedino za punjenje padajućeg izbornika kategorija u obrascu.)

### Pohrana datoteka

U našem use case modelu „sustav za pohranu datoteka" je **sekundarni akter** —
vanjski sustav s kojim aplikacija komunicira. U kodu je to sučelje:

```csharp
public interface IPohranaDatoteka
{
    Task<SpremljenaDatoteka> SpremiAsync(Stream sadrzaj, string izvorniNaziv, string mapa);
    Task ObrisiAsync(string url);
}
```

`MaterijaliServis` ne zna piše li se na disk, na S3 ili na Azure Blob:

```csharp
var spremljena = await _pohrana.SpremiAsync(sadrzaj, naziv, Mapa);

_db.Materijali.Add(new DemoMaterijal
{
    ProjektId = projektId,
    Tip = TipPoNastavku(spremljena.NazivDatoteke),
    Url = spremljena.Url,
    NazivDatoteke = spremljena.NazivDatoteke,
    Redoslijed = await SljedeciRedoslijedAsync(projektId)
});
```

Odluka o konkretnoj implementaciji pada na jednom jedinom mjestu:

```csharp
builder.Services.AddScoped<IPohranaDatoteka, LokalnaPohranaDatoteka>();
```

**Što smo dobili:** prelazak na cloud pohranu kod deploymenta znači novu klasu i
izmjenu tog jednog retka. Ni servis, ni kontroler, ni pogledi se ne diraju.
Isto sučelje može iskoristiti i TIM4-6 za profilne slike, bez pisanja pohrane ispočetka.

---

## Zaključak

SOLID u ovom dijelu nije primijenjen kao vježba, nego je riješio tri konkretna problema:

1. **Pravila struke su na jednom mjestu**, pa promjena pravila ne znači pretraživanje kontrolera.
2. **Nova pravila se dodaju bez diranja gotovog i otestiranog koda**, što je u sprintu od tjedan dana razlika između sigurne i rizične izmjene.
3. **Vanjski sustav za pohranu je zamjenjiv**, pa deployment ne traži prepisivanje aplikacije.

Cijena je veći broj manjih datoteka. Na projektu ove veličine to se isplatilo već
unutar istog sprinta, jer su se dvije od tri priče oslonile na kod napisan u prvoj.
