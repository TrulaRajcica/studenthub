namespace StudentHub.Web.Services.Profil;

/// <summary>Profilna slika mora biti PNG ili JPG (po nastavku naziva).</summary>
public class DopusteniFormatiSlike : IPraviloSlike
{
    private static readonly string[] Dopusteni = [".png", ".jpg", ".jpeg"];

    public string? Provjeri(PredlozenaSlika slika)
    {
        var nastavak = Path.GetExtension(slika.Naziv).ToLowerInvariant();

        return Dopusteni.Contains(nastavak)
            ? null
            : "Profilna slika mora biti PNG ili JPG.";
    }
}
