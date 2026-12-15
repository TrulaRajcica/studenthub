namespace StudentHub.Web.Services.Suradnja.Ponude.Obavijesti;

/// <summary>
/// Jedna obavijest, neovisna o kanalu kojim ce otici. Nema primatelja kao adresu nego kao osobu:
/// e-mail kanal ce uzeti adresu, obavijest u aplikaciji uzet ce ime, a dnevnik ni jedno ni drugo.
/// </summary>
public record PorukaKanala(string PrimateljEmail, string PrimateljIme, string Naslov, string Tekst);

/// <summary>
/// Kanal kojim obavijest stize do vlasnika projekta (TIM4-68).
///
/// Ovo je NASE sucelje: trazi samo gotovu poruku i nista ne zna o SMTP-u, predmetu maila
/// ni o tome kako se poruka salje. Postojeci <see cref="Racun.IEmailPosiljatelj"/> trazi
/// drukcije podatke, pa se na njega spaja preko <see cref="EmailKanalAdapter"/> (Adapter).
///
/// Ugovor koji vrijedi za sve kanale (LSP): metoda radi svoj posao ili baca iznimku,
/// a hvatanje je na pozivatelju - <see cref="ObavjestavacVlasnika"/> to radi na jednom mjestu.
/// </summary>
public interface IKanalObavijesti
{
    Task PosaljiAsync(PorukaKanala poruka);
}
