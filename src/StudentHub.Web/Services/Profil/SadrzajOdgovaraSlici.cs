namespace StudentHub.Web.Services.Profil;

/// <summary>
/// Provjerava da sadrzaj datoteke zaista odgovara formatu iz naziva (potpis PNG ili JPEG).
/// Bez ovoga bi se pod imenom "slika.png" mogla spremiti bilo kakva datoteka u javnu mapu.
/// </summary>
public class SadrzajOdgovaraSlici : IPraviloSlike
{
    private static readonly byte[] PotpisPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] PotpisJpeg = [0xFF, 0xD8, 0xFF];

    public string? Provjeri(PredlozenaSlika slika)
    {
        var nastavak = Path.GetExtension(slika.Naziv).ToLowerInvariant();
        var zaglavlje = slika.Zaglavlje.Span;

        var odgovara = nastavak switch
        {
            ".png"            => zaglavlje.StartsWith(PotpisPng),
            ".jpg" or ".jpeg" => zaglavlje.StartsWith(PotpisJpeg),
            _                 => true   // nepoznat nastavak odbija DopusteniFormatiSlike, ne ovo pravilo
        };

        return odgovara ? null : "Datoteka nije ispravna PNG ili JPG slika.";
    }
}
