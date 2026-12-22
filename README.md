# StudentHub — Platforma za feedback i suradnju na studentskim projektima

Projektni zadatak iz kolegija Programsko inženjerstvo.
Tim: Bruno Bebek · Tin Ramić · Kristijan Horvatić

[![CI](https://github.com/TrulaRajcica/studenthub/actions/workflows/ci.yml/badge.svg)](https://github.com/TrulaRajcica/studenthub/actions/workflows/ci.yml)

**Aplikacija je dostupna na:** https://studenthub-qurl.onrender.com

Demo prijava: `ana@algebra.hr` / `Test123!`

> Servis je na besplatnom planu: nakon 15 minuta bez prometa se uspava, pa prvo
> otvaranje zna trajati oko minutu. Disk je privremen — baza se pri svakom
> pokretanju iznova migrira i napuni demo podacima, a datoteke uploadane kroz
> aplikaciju ne preživljavaju restart.

Novi deploy se okida automatski pri svakom pushu u granu `main`.

---

## Preduvjeti

| Alat | Verzija | Provjera |
|---|---|---|
| .NET SDK | 10.0 (vidi `global.json`) | `dotnet --version` |
| Git | bilo koja novija | `git --version` |

Baza je **SQLite** i ne treba je instalirati — nastaje kao datoteka pri prvom pokretanju.

Ako `dotnet --version` javi drugu verziju od one u `global.json`, preuzmi točan SDK
s https://dotnet.microsoft.com/download i pokreni ponovno.

---

## Pokretanje (svježi klon)

```bash
git clone https://github.com/<organizacija>/studenthub.git
cd studenthub
cp .env.example .env          # Windows PowerShell: copy .env.example .env
dotnet restore
dotnet run --project src/StudentHub.Web
```

Aplikacija se otvara na **http://localhost:5080**.

To je sve. Pri pokretanju se automatski:
1. primjenjuju EF Core migracije i stvara `studenthub.db`
2. upisuju početni (seed) podaci ako je baza prazna

Nema ručnog kreiranja baze ni pokretanja skripti.

---

## Testni računi iz seed podataka

| E-mail | Lozinka | Uloga |
|---|---|---|
| ana@algebra.hr | Test123! | student |
| ivan@algebra.hr | Test123! | student |
| admin@algebra.hr | Test123! | administrator |

---

## Struktura repozitorija

```
src/StudentHub.Web/        ASP.NET Core MVC aplikacija
  Models/                  EF Core entiteti (Korisnik, Projekt, Feedback, ...)
  Data/                    DbContext, migracije, seed podaci
  Controllers/             kontroleri po modulima
  Views/                   Razor pogledi
tests/StudentHub.Tests/    smoke testovi
docs/                      dijagrami i dokumentacija
```

---

## Obnova zaboravljene lozinke i e-mail

Na prijavi postoji poveznica „Zaboravljena lozinka?". Korisnik upiše e-mail, a ako račun postoji, dobiva
poveznicu koja vrijedi 60 minuta i može se iskoristiti samo jednom (u bazi se čuva samo SHA-256 sažetak tokena).

**Bez SMTP-a** (lokalni razvoj, demo) poruka se ne šalje nego se zapisuje u log, pa se poveznica pročita iz
izlaza aplikacije (`dotnet run`, odnosno Logs na Renderu).

**Sa SMTP-om** postavi varijable okoline (lozinku nikad ne upisuj u `appsettings.json` ni u repozitorij):

```bash
Email__Smtp__Host=smtp.example.com
Email__Smtp__Port=587
Email__Smtp__Korisnik=korisnik
Email__Smtp__Lozinka=...
Email__Smtp__Posiljatelj=studenthub@example.com
Obnova__JavniUrl=https://studenthub-qurl.onrender.com   # iz njega se grade poveznice u e-mailu
```

---

## Oblikovni obrasci: privatnost i vidljivost profila (TIM4-138)

Student bira tko smije vidjeti koji dio njegovog profila (stranica `/Privatnost`). Postavke se
poštuju na tuđem profilu (`/Korisnici/Profil/{id}`) i u pretrazi korisnika (`/Korisnici`).
Razine: javno, samo prijavljeni, samo suradnici (dijele barem jedan projekt) i privatno.
Vlasnik uvijek vidi sve svoje.

| Obrazac | Klasa | Problem koji rješava | Zašto baš taj obrazac |
|---|---|---|---|
| Singleton (kreacijski) | `KatalogRazinaVidljivosti` | Popis razina i zadane vrijednosti čitaju obrazac privatnosti, provjera spremanja i odabir strategije. | Podaci su nepromjenjivi i isti za sve, pa je jedna dijeljena instanca dovoljna i sigurna za više niti. Registrirana je kao `AddSingleton` u `Program.cs`, a klijenti ovise o sučelju `IKatalogRazinaVidljivosti`, pa se u testu može zamijeniti. |
| Decorator (strukturni) | `SakrijEmail`, `SakrijVjestine`, `SakrijProjekte` nad `IPrikazProfila` | Svaki profil ima drukčiju kombinaciju skrivenih dijelova. | Svaka postavka je jedan omotač koji skriva jedan dio, a omotači se slažu u bilo kojoj kombinaciji. Bez obrasca bi trebala klasa za svaku kombinaciju (2³ = 8) ili niz `if` uvjeta u prikazu. |
| Strategy (ponašajni) | `SviVide`, `SamoPrijavljeni`, `SamoSuradnici`, `Nitko` (`IStrategijaVidljivosti`) | Pravilo "tko smije vidjeti" ovisi o razini vidljivosti. | `ProvjeraVidljivosti` bira strategiju po razini umjesto lanca uvjeta. Nova razina je nova klasa i jedan redak u `Program.cs`, a servisi se ne mijenjaju (OCP). |

Kako rade zajedno: `SastavljacPrikaza` za gledatelja pita strategiju smije li vidjeti svaki dio, a za
svaki dio koji ne smije omota prikaz odgovarajućim dekoratorom.
Pretraga traži samo po imenu i prezimenu (ne po e-mailu), da se skriveni
e-mail ne može otkriti pogađanjem.

---

## Oblikovni obrasci: ponuda za suradnju (TIM4-68)

Student na stranici tuđeg projekta vidi sekciju „Traže se suradnici", pošalje ponudu s popratnom
porukom, a svoje ponude povlači na `/Ponude/Moje`. Vlasnik projekta dobiva obavijest i kad ponuda
stigne i kad se povuče.

| Obrazac | Klasa | Problem koji rješava | Zašto baš taj obrazac |
|---|---|---|---|
| Factory Method (kreacijski) | `ObavjestavacVlasnika.KreirajKanal()`, podrazredi `EmailObavjestavacVlasnika` i `DnevnikObavjestavacVlasnika` | Vlasnik mora dobiti obavijest, ali kanal nije isti svugdje: u razvoju je dovoljan zapis u dnevnik, u pogonu ide e-mail, sutra može doći obavijest u aplikaciji. | Nadrazred zna *kada* treba kanal i što u poruci piše, podrazred bira *koji* je kanal. Novi kanal je novi podrazred i jedan redak u `Program.cs`, a `ObavjestavacVlasnika` se ne dira (OCP). `ObavijestiAsync` namjerno nije `virtual`: podrazred smije promijeniti kanal, ali ne i tekst ni to da greška u slanju ne ruši ponudu. |
| Adapter (strukturni) | `EmailKanalAdapter` nad postojećim `IEmailPosiljatelj` | Obavijesti trebaju kanal koji prima gotovu poruku (`IKanalObavijesti`), a `IEmailPosiljatelj` iz TIM4-188 traži primatelja, predmet i tijelo odvojeno. Pošiljatelja ne smijemo mijenjati — koriste ga obnova lozinke i obavijesti o odgovorima na feedback. | Adapter implementira *naše* sučelje, a unutra drži *tuđi* objekt i prevodi poziv. Prijevod je jedino što radi: ne formatira tekst, ne odlučuje šalje li se obavijest i ne hvata iznimke. Cijeli adapter je jedan redak. |
| Template Method (ponašajni) | `ObradaPonude`, podrazredi `SlanjePonude` i `PovlacenjePonude` | Slanje i povlačenje su isti tijek: provjeri pravila → promijeni ponudu → spremi → obavijesti vlasnika. Napisani kao dva zasebna servisa, taj bi tijek postojao dvaput i popravak u jednom lako bi se zaboravio u drugom. | Redoslijed koraka stoji na jednom mjestu (`ObradiAsync`), a podrazredi popunjavaju dva koraka koja se stvarno razlikuju (`PripremiAsync`, `PrimijeniPromjenu`). `ObradiAsync` nije `virtual`, pa podrazred smije promijeniti korake, ali ne i njihov redoslijed. |

Kako rade zajedno: `SlanjePonude` i `PovlacenjePonude` dijele kostur iz `ObradaPonude`, koji na kraju
pozove `ObavjestavacVlasnika`; on od tvorničke metode zatraži kanal, a u pogonu je taj kanal adapter
nad postojećim pošiljateljem e-maila.

Pravila su odvojene klase (`Services/Suradnja/Ponude/Pravila/`) i ubrizgavaju se kao `IEnumerable<…>`,
isto kao kod feedbacka: novo pravilo je nova klasa i jedan redak u `Program.cs`.

Pravilo „najviše jedna **aktivna** ponuda po kandidatu na istom oglasu" stoji na dva mjesta — u
`JednaAktivnaPonudaPoOglasu` da korisnik dobije poruku, i u bazi kao djelomičan jedinstven indeks
(migracija `JednaAktivnaPonuda`) da dva istovremena zahtjeva ne provuku dvije ponude. Filtar
`Status = 'NaCekanju'` je bitan: nakon povlačenja ili odbijanja kandidat se smije ponovno prijaviti.

---

## Resetiranje baze

Ako baza dođe u neispravno stanje, obriši datoteku i pokreni ponovno:

```bash
rm src/StudentHub.Web/studenthub.db        # Windows: del ...\studenthub.db
dotnet run --project src/StudentHub.Web
```

---

## Testovi i pokrivenost koda

Svi testovi:

```bash
dotnet test
```

Testovi s mjerenjem pokrivenosti:

```bash
dotnet test --settings coverlet.runsettings --collect:"XPlat Code Coverage" --results-directory ./rezultati-testova
```

> Projekt koristi **xUnit 2.9.3 + coverlet.collector**, pa se pokrivenost mjeri kolektorom
> `XPlat Code Coverage`. Prekidač `dotnet test --coverage` radi samo na Microsoft.Testing.Platformu
> i kod nas ne postoji.

`coverlet.runsettings` iz mjerenja izbacuje generirane migracije i Razor poglede. Bez toga
postotak izgleda puno bolje nego što jest, jer same migracije nose preko 15 000 redaka.

### HTML izvještaj

```bash
dotnet tool install --global dotnet-reportgenerator-globaltool
```

```bash
reportgenerator -reports:"./rezultati-testova/**/coverage.cobertura.xml" -targetdir:"./izvjestaj-pokrivenosti" -reporttypes:"Html;TextSummary"
```

Izvještaj se zatim otvori iz `izvjestaj-pokrivenosti/index.html`. Isti izvještaj nastaje i na
svakom CI buildu, pa se može preuzeti iz GitHub Actionsa (artifact `izvjestaj-pokrivenosti`),
bez pokretanja ičega lokalno.

### CI/CD

`.github/workflows/ci.yml` se pokreće na svaki push u `main` i na svaki pull request. Radi
restore, build u `Release`, sve testove s mjerenjem pokrivenosti, provjeru da nema nemigriranih
promjena modela, te objavljuje HTML izvještaj i `.trx` rezultate kao artifacte. Sažetak
pokrivenosti ispiše se i na stranici samog builda.

### Testovi modula 3 - suradnja, oglasi i feedback (TIM4-206)

Modul 3 je pokriven u dva sloja, kako traže vježbe: jedinični testovi koriste dublere za
ostale slojeve, integracijski ne koriste nijedan.

| Datoteka | Vrsta | Što pokriva |
|---|---|---|
| `Integracija/PonudeControllerIntegracijskiTesti.cs` | integracijski | slanje i povlačenje ponude kroz pravi HTTP, uključujući već poslanu ponudu, zatvoren i popunjen oglas, ponudu na vlastiti projekt i tuđe povlačenje |
| `Integracija/OglasiControllerIntegracijskiTesti.cs` | integracijski | objava oglasa, tuđi projekt, neobjavljena skica, nepoznata vještina |
| `Integracija/FeedbackControllerIntegracijskiTesti.cs` | integracijski | objava, uređivanje, brisanje komentara i odgovori, uz provjeru soft deletea u bazi |
| `FeedbackKontrolerTesti.cs`, `OglasiKontrolerTesti.cs` | jedinični (Moq) | kontroler sam: koga pita, kada servis uopće ne pozove i kamo vraća korisnika |
| `PisanjeSDublerimaTesti.cs` | jedinični (Moq) | servisi s mockiranim pravilima: staje na prvom koje odbije, tada ništa ne sprema |
| `PravilaModula3Testi.cs` | jedinični | svako pravilo zasebno, uključujući granice duljine do kojih servis ne stigne |
| `KanaliObavijestiTesti.cs` | jedinični (ručni dubler) | dnevnički kanal i njegov obavjestavač, druga grana Factory Methoda |
| `RubniSlucajeviServisaTesti.cs` | jedinični | obrambene grane servisa: nepostojeći kandidat, poruka `null`, prosjek nepostojećeg projekta |

Dubleri po Meszarosu: Moq objekti su *mock* (provjerava se interakcija, npr.
`Verify(..., Times.Never)`), `SnimacObavijesti` i `SnimacDnevnika` su *spy*, `TestBaza` je
*fake*, a prazan skup pravila *dummy*.

`PonudeController` se namjerno pokriva samo integracijski: `SlanjePonude` i `PovlacenjePonude`
su konkretne klase s ne-virtualnim metodama, jer template metoda ne smije biti nadjačana.
Moq ih zato ne može zamijeniti, a mijenjati dizajn zbog testa nije u redu.

Pokrivenost modula 3 nakon ovoga: `PonudeController` i `OglasiController` 100 %,
`FeedbackController` 97,3 %, svi servisi i pravila 100 % linija. Dvije klase
(`ObradaPonude`, `PovlacenjePonude`) imaju 75 % grananja jer im je ostatak obrambena
provjera koju referencijalni integritet baze čini nedostižnom.

Testovi su provjereni i mutacijama: `OglasId <= 0` u `PonudeControlleru`, provjera statusa u
`OglasMoraBitiOtvoren`, ponovno punjenje liste vještina u `OglasiControlleru` i provjera autora
u `SamoAutorSmijeMijenjati`. Svaka izmjena obori barem jedan test, dakle testovi doista mogu pasti.

---

## Oblikovni obrasci

Svaki član tima implementira po jedan obrazac iz svake kategorije u svom modulu.

### Modul 2 - Projekti (Bruno Bebek)

| Kategorija | Obrazac | Klasa |
|---|---|---|
| Kreacijski | Builder | `Services/Projekti/Uredivanje/IzmjenaProjekta.cs` |
| Strukturni | Facade | `Services/Projekti/Uredivanje/UredivanjeProjektaFasada.cs` |
| Ponašajni | Observer | `Services/Projekti/Uredivanje/Obavijesti/IPretplatnikNaPromjenuProjekta.cs` |

**Builder - `IzmjenaProjekta.Graditelj`**
Problem: izmjena projekta nosi više polja koja se ne mijenjaju uvijek sva, pa bi konstruktor s pet
parametara bio nepregledan i lako bi se zamijenio redoslijed dvaju `string` argumenata.
Zašto baš Builder: zahtjev se slaže imenovanim koracima (`SNazivom`, `SOpisom`, `UKategoriji`), a
`Sagradi()` na kraju provjerava je li složen do kraja i vraća nepromjenjiv objekt. Poslovna pravila
nad sadržajem namjerno su izvan graditelja, pa on ostaje bez ovisnosti o bazi.

**Facade - `UredivanjeProjektaFasada`**
Problem: uređivanje projekta dira tri odvojena podsustava - pravila izmjene, bazu i pretplatnike na
promjenu. Da ih zove kontroler, morao bi znati njihov redoslijed i što se radi kad jedan zakaže.
Zašto baš Facade: kontroler dobiva jedan ulaz (`PrimijeniAsync`) i jedan rezultat, a sve ispod ostaje
skriveno. Fasada ne preuzima odluke podsustava - pravila i dalje odlučuju je li izmjena dopuštena, a
pretplatnici što se događa poslije; fasada samo slaže redoslijed.

**Observer - `IPretplatnikNaPromjenuProjekta`**
Problem: nakon izmjene projekta mora se dogoditi više nepovezanih stvari (revizijski zapis, datum
zadnje izmjene, sutra e-mail ili osvježavanje predmemorije). Da je sve to u servisu, svaka nova
posljedica značila bi izmjenu servisa.
Zašto baš Observer: fasada objavi događaj `PromjenaProjekta`, a pretplatnici reagiraju neovisno jedan
o drugome. Trenutni pretplatnici su `ZapisPromjeneUDnevnik` i `OsvjeziDatumIzmjene`; treći se dodaje
kao nova klasa i jedan redak u `Program.cs`, bez ijedne izmjene fasade.

---

## Pravila rada s repozitorijem

- Radi se na granama, nikad izravno na `main`
- Naziv grane po kartici iz Jire: `feature/SH-12-prikaz-liste-projekata`
- Spajanje isključivo kroz pull request koji je odobrio drugi član tima
- U repozitorij **ne idu**: `.env`, `*.db`, `bin/`, `obj/`
- U kodu **nema apsolutnih putanja** — koristi `Path.Combine` i relativne putanje
