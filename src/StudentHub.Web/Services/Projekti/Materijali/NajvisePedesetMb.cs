namespace StudentHub.Web.Services.Projekti.Materijali;

/// <summary>Kriterij prihvacanja TIM4-61: najvise 50 MB po datoteci.</summary>
public class NajvisePedesetMb : IPraviloDatoteke
{
    public const long Granica = 50L * 1024 * 1024;

    public string? Provjeri(PredlozenaDatoteka datoteka)
    {
        if (datoteka.Velicina <= 0)
            return "Datoteka je prazna.";

        if (datoteka.Velicina > Granica)
            return $"Datoteka je {datoteka.Velicina / 1024.0 / 1024.0:0.0} MB, a dopušteno je najviše 50 MB.";

        return null;
    }
}
