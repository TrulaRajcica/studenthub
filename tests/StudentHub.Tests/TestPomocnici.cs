using StudentHub.Web.Services.Pohrana;

namespace StudentHub.Tests;

/// <summary>
/// Pohrana datoteka u memoriji: ne dira disk, a pamti sto je spremljeno i obrisano.
/// Moze se zamijeniti za pravu pohranu bas zato sto servisi ovise o IPohranaDatoteka (DIP).
/// </summary>
internal sealed class LaznaPohrana : IPohranaDatoteka
{
    private int _brojac;

    public List<string> Spremljeno { get; } = new();
    public List<string> Obrisano { get; } = new();

    public Task<SpremljenaDatoteka> SpremiAsync(Stream sadrzaj, string izvorniNaziv, string mapa)
    {
        var url = $"/{mapa}/{++_brojac}{Path.GetExtension(izvorniNaziv)}";
        Spremljeno.Add(url);
        return Task.FromResult(new SpremljenaDatoteka(url, izvorniNaziv, sadrzaj.Length));
    }

    public Task ObrisiAsync(string url)
    {
        Obrisano.Add(url);
        return Task.CompletedTask;
    }
}
