namespace StudentHub.Web.Services.Racun;

/// <summary>
/// Hashiranje i provjera lozinki. Servisi ovise o ovom sucelju, a ne o bcryptu (DIP):
/// algoritam se mijenja na jednom mjestu, a testovi koriste brzi hasher umjesto cost-faktora 12.
/// </summary>
public interface IHashLozinke
{
    string Hash(string lozinka);

    /// <summary>Provjerava lozinku prema hashu. Neispravan hash je pogresna lozinka, ne iznimka.</summary>
    bool Provjeri(string lozinka, string hash);

    /// <summary>
    /// Ispravan hash koji ne pripada nikome. Prijava ga provjerava kad e-mail ne postoji, da provjera
    /// traje jednako dugo kao i za postojeci e-mail i da se po vremenu odgovora ne mogu pogadati racuni.
    /// </summary>
    string HashKojiNikomeNePripada { get; }
}
