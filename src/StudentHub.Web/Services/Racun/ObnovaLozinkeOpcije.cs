namespace StudentHub.Web.Services.Racun;

/// <summary>Postavke obnove lozinke, iz odjeljka "Obnova".</summary>
public class ObnovaLozinkeOpcije
{
    /// <summary>Koliko dugo poveznica vrijedi (kriterij TIM4-188: ograniceni rok valjanosti).</summary>
    public int ValjanostMinuta { get; set; } = 60;

    /// <summary>
    /// Javni URL aplikacije za poveznice u e-mailu (npr. https://studenthub-qurl.onrender.com).
    /// Ako je zadan, poveznica se gradi iz njega, a ne iz Host zaglavlja zahtjeva: inace bi napadac
    /// mogao poslati zahtjev s tudim Host-om pa bi zrtvi stigla poveznica na napadacevu stranicu.
    /// </summary>
    public string? JavniUrl { get; set; }
}
