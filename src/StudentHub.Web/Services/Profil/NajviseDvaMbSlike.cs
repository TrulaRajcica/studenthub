namespace StudentHub.Web.Services.Profil;

/// <summary>
/// Najvise 2 MB po profilnoj slici. Preglednik obrezanu sliku salje kao malu sliku (256x256),
/// pa je ova granica velikodusna za normalnu upotrebu, a zaustavlja zlouporabu.
/// </summary>
public class NajviseDvaMbSlike : IPraviloSlike
{
    public const long Granica = 2L * 1024 * 1024;

    public string? Provjeri(PredlozenaSlika slika)
    {
        if (slika.Velicina <= 0)
            return "Slika je prazna.";

        if (slika.Velicina > Granica)
            return $"Slika je {slika.Velicina / 1024.0 / 1024.0:0.0} MB, a dopušteno je najviše 2 MB.";

        return null;
    }
}
