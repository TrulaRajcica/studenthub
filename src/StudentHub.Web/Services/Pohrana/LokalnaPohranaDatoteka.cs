namespace StudentHub.Web.Services.Pohrana;

/// <summary>
/// Implementacija pohrane na lokalnom disku (wwwroot). Dovoljna za razvoj i obranu;
/// zamjena za S3/Azure Blob znaci samo novu klasu i jedan redak u Program.cs.
/// </summary>
public class LokalnaPohranaDatoteka : IPohranaDatoteka
{
    private readonly IWebHostEnvironment _okolina;
    private readonly ILogger<LokalnaPohranaDatoteka> _log;

    public LokalnaPohranaDatoteka(IWebHostEnvironment okolina, ILogger<LokalnaPohranaDatoteka> log)
    {
        _okolina = okolina;
        _log = log;
    }

    public async Task<SpremljenaDatoteka> SpremiAsync(Stream sadrzaj, string izvorniNaziv, string mapa)
    {
        var cistNaziv = Path.GetFileName(izvorniNaziv);                 // bez putanje iz preglednika
        var nastavak = Path.GetExtension(cistNaziv).ToLowerInvariant();
        var naDisku = $"{Guid.NewGuid():N}{nastavak}";                  // nikad ne koristimo naziv iz uploada

        var mapaNaDisku = Path.Combine(_okolina.WebRootPath, mapa);
        Directory.CreateDirectory(mapaNaDisku);

        var putanja = Path.Combine(mapaNaDisku, naDisku);
        await using (var izlaz = File.Create(putanja))
            await sadrzaj.CopyToAsync(izlaz);

        var velicina = new FileInfo(putanja).Length;
        return new SpremljenaDatoteka($"/{mapa}/{naDisku}", cistNaziv, velicina);
    }

    public Task ObrisiAsync(string url)
    {
        // brisemo samo ono sto smo sami spremili: relativni URL unutar wwwroot
        if (string.IsNullOrWhiteSpace(url) || !url.StartsWith('/'))
            return Task.CompletedTask;

        var relativno = url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var putanja = Path.GetFullPath(Path.Combine(_okolina.WebRootPath, relativno));

        // Korijen mora zavrsavati separatorom: bez njega bi golo StartsWith propustilo
        // susjednu mapu istog prefiksa (npr. wwwroot-backup pokraj wwwroota).
        var korijen = Path.GetFullPath(_okolina.WebRootPath);
        if (!korijen.EndsWith(Path.DirectorySeparatorChar))
            korijen += Path.DirectorySeparatorChar;

        if (!putanja.StartsWith(korijen, StringComparison.Ordinal))
        {
            _log.LogWarning("Pokusaj brisanja izvan wwwroot: {Url}", url);
            return Task.CompletedTask;
        }

        if (File.Exists(putanja)) File.Delete(putanja);
        return Task.CompletedTask;
    }
}
