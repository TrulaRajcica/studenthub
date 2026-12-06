namespace StudentHub.Web.Services.Projekti.Materijali;

/// <summary>Kriterij prihvacanja TIM4-61: podrzani formati su PNG, JPG, MP4 i PDF.</summary>
public class DopusteniFormati : IPraviloDatoteke
{
    private static readonly string[] Dopusteni = [".png", ".jpg", ".jpeg", ".mp4", ".pdf"];

    public string? Provjeri(PredlozenaDatoteka datoteka)
    {
        var nastavak = Path.GetExtension(datoteka.Naziv).ToLowerInvariant();

        return Dopusteni.Contains(nastavak)
            ? null
            : "Podržani su samo PNG, JPG, MP4 i PDF. Za ostalo dodaj poveznicu na repozitorij.";
    }
}
