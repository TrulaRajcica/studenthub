namespace StudentHub.Web.Services.Projekti.Uredivanje.Obavijesti;

/// <summary>Dogadaj: projekt je izmijenjen. Nosi samo cinjenice, bez ovisnosti o web sloju.</summary>
public record PromjenaProjekta(
    int ProjektId,
    int VlasnikId,
    IReadOnlyList<string> PromijenjenaPolja,
    DateTime Trenutak);

/// <summary>
/// Oblikovni obrazac: OBSERVER (ponasajni).
/// Problem: nakon izmjene projekta mora se dogoditi vise nepovezanih stvari
/// (revizijski zapis, datum zadnje izmjene, sutra e-mail ili osvjezavanje predmemorije).
/// Da je sve to u servisu, svaka nova posljedica znacila bi izmjenu servisa.
/// Rjesenje: servis objavi dogadaj, a pretplatnici reagiraju. Servis ne zna tko slusa
/// ni koliko ih ima; novi pretplatnik je nova klasa i jedan redak u Program.cs.
///
/// Ugovor koji vrijedi za sve pretplatnike (LSP): metoda ne baca iznimku.
/// Izmjena je u tom trenutku vec spremljena i ne smije pasti zbog nuspojave.
/// </summary>
public interface IPretplatnikNaPromjenuProjekta
{
    Task ObavijestiAsync(PromjenaProjekta promjena);
}
