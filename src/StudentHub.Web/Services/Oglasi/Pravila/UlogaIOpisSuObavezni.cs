using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Oglasi.Pravila;

/// <summary>Kriterij TIM4-52: oglas sadrzi opis uloge.</summary>
public class NazivUlogeJeObavezan : IPraviloOglasa
{
    public string Polje => "NazivUloge";

    public Task<string?> ProvjeriAsync(NoviOglas p, int vlasnikId, StudentHubDbContext db)
    {
        var naziv = (p.NazivUloge ?? "").Trim();
        if (naziv.Length == 0) return Task.FromResult<string?>("Naziv uloge ne smije biti prazan.");
        if (naziv.Length > 100) return Task.FromResult<string?>("Naziv uloge smije imati najviše 100 znakova.");
        return Task.FromResult<string?>(null);
    }
}

public class OpisUlogeJeObavezan : IPraviloOglasa
{
    public const int NajviseZnakova = 2000;

    public string Polje => "Opis";

    public Task<string?> ProvjeriAsync(NoviOglas p, int vlasnikId, StudentHubDbContext db)
    {
        var opis = (p.Opis ?? "").Trim();
        if (opis.Length == 0) return Task.FromResult<string?>("Opis uloge ne smije biti prazan.");
        if (opis.Length > NajviseZnakova)
            return Task.FromResult<string?>($"Opis smije imati najviše {NajviseZnakova} znakova.");
        return Task.FromResult<string?>(null);
    }
}
