using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Projekti.Pravila;

public class NazivJeObavezan : IPraviloProjekta
{
    public string Polje => "Naziv";

    public Task<string?> ProvjeriAsync(NoviProjekt p, int vlasnikId, StudentHubDbContext db)
    {
        var naziv = (p.Naziv ?? "").Trim();
        if (naziv.Length == 0) return Task.FromResult<string?>("Naziv projekta ne smije biti prazan.");
        if (naziv.Length > 150) return Task.FromResult<string?>("Naziv smije imati najviše 150 znakova.");
        return Task.FromResult<string?>(null);
    }
}

public class OpisJeObavezan : IPraviloProjekta
{
    public string Polje => "Opis";

    public Task<string?> ProvjeriAsync(NoviProjekt p, int vlasnikId, StudentHubDbContext db)
    {
        var opis = (p.Opis ?? "").Trim();
        if (opis.Length == 0) return Task.FromResult<string?>("Opis projekta ne smije biti prazan.");
        if (opis.Length > 2000) return Task.FromResult<string?>("Opis smije imati najviše 2000 znakova.");
        return Task.FromResult<string?>(null);
    }
}
