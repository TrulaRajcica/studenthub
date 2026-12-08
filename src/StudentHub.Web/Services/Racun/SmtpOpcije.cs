namespace StudentHub.Web.Services.Racun;

/// <summary>
/// Postavke SMTP poslužitelja, iz odjeljka "Email:Smtp". Lozinku NE upisivati u appsettings.json,
/// nego u varijablu okoline (Email__Smtp__Lozinka). Bez Host-a aplikacija ne šalje stvarne e-mailove
/// nego poveznicu zapisuje u log (<see cref="DnevnikEmailPosiljatelj"/>).
/// </summary>
public class SmtpOpcije
{
    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public string? Korisnik { get; set; }
    public string? Lozinka { get; set; }

    /// <summary>Adresa pošiljatelja; ako nije zadana, koristi se korisničko ime.</summary>
    public string? Posiljatelj { get; set; }

    public bool KoristiSsl { get; set; } = true;
}
