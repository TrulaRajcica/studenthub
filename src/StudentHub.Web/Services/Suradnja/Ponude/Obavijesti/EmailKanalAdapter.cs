using StudentHub.Web.Services.Racun;

namespace StudentHub.Web.Services.Suradnja.Ponude.Obavijesti;

/// <summary>
/// Oblikovni obrazac: ADAPTER (strukturni).
///
/// Problem: obavijesti o ponudama trebaju kanal koji prima gotovu poruku
/// (<see cref="IKanalObavijesti"/>), a vec imamo <see cref="IEmailPosiljatelj"/> iz TIM4-188
/// koji trazi primatelja, predmet i tijelo kao tri odvojena podatka. Posiljatelj se ne dira:
/// koriste ga obnova lozinke i obavijesti o odgovorima na feedback.
///
/// Rjesenje: adapter implementira NASE sucelje, a unutra drzi TUDI objekt i prevodi poziv.
/// Prijevod je jedino sto radi - ne formatira tekst, ne odlucuje salje li se obavijest
/// i ne hvata iznimke. Cim bi poceo bilo sto od toga, prestao bi biti adapter.
/// </summary>
public class EmailKanalAdapter : IKanalObavijesti
{
    private readonly IEmailPosiljatelj _posiljatelj;

    public EmailKanalAdapter(IEmailPosiljatelj posiljatelj) => _posiljatelj = posiljatelj;

    /// <summary>PorukaKanala (nasa) -> PorukaEmaila (tuda). Cijeli adapter je ovaj jedan redak.</summary>
    public Task PosaljiAsync(PorukaKanala poruka) =>
        _posiljatelj.PosaljiAsync(new PorukaEmaila(poruka.PrimateljEmail, poruka.Naslov, poruka.Tekst));
}
