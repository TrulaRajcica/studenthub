using StudentHub.Web.Services.Racun;

namespace StudentHub.Tests;

/// <summary>
/// Brzi hasher za testove: bcrypt s cost-faktorom 12 traje desetinku sekunde po pozivu, a ovdje nas zanima
/// logika, ne algoritam. Moze se zamijeniti samo zato sto servisi ovise o IHashLozinke (DIP).
/// </summary>
internal sealed class BrziHash : IHashLozinke
{
    public int BrojProvjera { get; private set; }

    public string Hash(string lozinka) => "hash:" + lozinka;

    public bool Provjeri(string lozinka, string hash)
    {
        BrojProvjera++;
        return hash == "hash:" + lozinka;
    }

    public string HashKojiNikomeNePripada => "hash:<nitko>";
}

/// <summary>E-mail posiljatelj koji samo pamti poruke (ili baca gresku, kad zelimo probati neuspjeh).</summary>
internal sealed class SnimacEmaila : IEmailPosiljatelj
{
    public List<PorukaEmaila> Poslano { get; } = new();
    public bool BaciGresku { get; set; }

    public Task PosaljiAsync(PorukaEmaila poruka)
    {
        if (BaciGresku) throw new EmailNijePoslanException("Slanje namjerno ne uspijeva.");
        Poslano.Add(poruka);
        return Task.CompletedTask;
    }
}

/// <summary>Sat kojim upravlja test: istek poveznice se provjerava bez cekanja.</summary>
internal sealed class RucnoVrijeme : TimeProvider
{
    private DateTimeOffset _sada;

    public RucnoVrijeme(DateTimeOffset pocetak) => _sada = pocetak;

    public override DateTimeOffset GetUtcNow() => _sada;

    public void Pomakni(TimeSpan razmak) => _sada += razmak;
}
