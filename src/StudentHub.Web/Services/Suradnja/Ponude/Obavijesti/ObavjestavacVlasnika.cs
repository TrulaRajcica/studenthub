namespace StudentHub.Web.Services.Suradnja.Ponude.Obavijesti;

/// <summary>Sto se dogodilo s ponudom. Odreduje tekst obavijesti, ne i kanal.</summary>
public enum DogadajPonude { Poslana, Povucena }

/// <summary>Cinjenice o dogadaju, bez ijedne rijeci gotovog teksta i bez ikakve veze s kanalom.</summary>
public record ObavijestVlasniku(
    DogadajPonude Dogadaj,
    string VlasnikEmail,
    string VlasnikIme,
    string KandidatIme,
    string NazivProjekta,
    string NazivUloge,
    int ProjektId,
    string? Poruka);

/// <summary>
/// Oblikovni obrazac: FACTORY METHOD (kreacijski).
///
/// Problem: vlasnik projekta mora dobiti obavijest o novoj i o povucenoj ponudi, ali kanal
/// nije isti u svakoj okolini - u razvoju je dovoljan zapis u dnevnik, u pogonu ide e-mail,
/// a sutra moze doci obavijest u aplikaciji. Da kanal nastaje usred koda koji salje obavijest,
/// svaki novi kanal znacio bi izmjenu tog koda.
///
/// Rjesenje: <see cref="KreirajKanal"/> je apstraktna metoda koju popunjava podrazred.
/// Nadrazred zna KADA treba kanal i sto se u poruci pise; podrazred odlucuje KOJI je kanal.
/// Novi kanal je novi podrazred, a ovaj razred se ne dira (OCP).
///
/// <see cref="ObavijestiAsync"/> namjerno nije virtual: podrazred smije promijeniti kanal,
/// ali ne i tekst ni to da se greska u slanju ne prosljeduje dalje.
/// </summary>
public abstract class ObavjestavacVlasnika
{
    private readonly ILogger _log;

    protected ObavjestavacVlasnika(ILogger log) => _log = log;

    /// <summary>Tvornicka metoda: koji kanal, odlucuje podrazred.</summary>
    protected abstract IKanalObavijesti KreirajKanal();

    /// <summary>
    /// Ugovor prema <see cref="ObradaPonude"/>: nikad ne baca. Ponuda je u trenutku poziva
    /// vec spremljena i ne smije propasti zato sto mail posluzitelj ne radi.
    /// </summary>
    public async Task ObavijestiAsync(ObavijestVlasniku o)
    {
        var poruka = Sastavi(o);

        try
        {
            await KreirajKanal().PosaljiAsync(poruka);
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Obavijest o ponudi ({Dogadaj}) nije poslana vlasniku {Primatelj}.",
                o.Dogadaj, o.VlasnikEmail);
        }
    }

    /// <summary>Tekst je isti za sve kanale, pa zivi na jednom mjestu.</summary>
    private static PorukaKanala Sastavi(ObavijestVlasniku o)
    {
        var naslov = o.Dogadaj switch
        {
            DogadajPonude.Poslana  => $"Nova ponuda za ulogu {o.NazivUloge} – {o.NazivProjekta}",
            DogadajPonude.Povucena => $"Povučena ponuda za ulogu {o.NazivUloge} – {o.NazivProjekta}",
            _                      => $"Promjena na ponudi – {o.NazivProjekta}"
        };

        var uvod = o.Dogadaj switch
        {
            DogadajPonude.Poslana  => $"Stigla je nova ponuda za suradnju na projektu \"{o.NazivProjekta}\".",
            DogadajPonude.Povucena => $"Ponuda za suradnju na projektu \"{o.NazivProjekta}\" je povučena.",
            _                      => $"Promjena na ponudi za projekt \"{o.NazivProjekta}\"."
        };

        var popratna = o.Dogadaj == DogadajPonude.Poslana && !string.IsNullOrWhiteSpace(o.Poruka)
            ? $"\n\nPopratna poruka:\n\n{o.Poruka}"
            : "";

        var tekst =
            $"""
             Bok {o.VlasnikIme},

             {uvod}
             Uloga: {o.NazivUloge}
             Kandidat: {o.KandidatIme}{popratna}

             Pristigle ponude vidiš na stranici projekta: /Projekti/Detalji/{o.ProjektId}
             """;

        return new PorukaKanala(o.VlasnikEmail, o.VlasnikIme, naslov, tekst);
    }
}
