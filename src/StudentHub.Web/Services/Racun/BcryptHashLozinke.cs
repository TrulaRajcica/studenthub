namespace StudentHub.Web.Services.Racun;

/// <summary>
/// bcrypt s cost faktorom iz kartice TIM4-181 (najmanje 12). Samo prosljeduje staticnoj klasi
/// <see cref="Lozinka"/>, koja ostaje jedino mjesto koje zna algoritam (koristi je i seed).
/// Registrirano kao singleton: nema stanja, a "hash koji nikome ne pripada" racuna se samo jednom.
/// </summary>
public class BcryptHashLozinke : IHashLozinke
{
    private readonly Lazy<string> _laznihash = new(() => Lozinka.Hash("lozinka-koja-ne-pripada-nikome"));

    public string Hash(string lozinka) => Lozinka.Hash(lozinka);

    public bool Provjeri(string lozinka, string hash) => Lozinka.Provjeri(lozinka, hash);

    public string HashKojiNikomeNePripada => _laznihash.Value;
}
