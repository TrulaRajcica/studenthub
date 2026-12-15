using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Profil.Privatnost;

/// <summary>Jesu li dva korisnika suradnici, to jest dijele li barem jedan projekt.</summary>
public interface IProvjeraSuradnje
{
    Task<bool> SuSuradniciAsync(int korisnikA, int korisnikB);
}

public class ProvjeraSuradnje : IProvjeraSuradnje
{
    private readonly StudentHubDbContext _db;

    public ProvjeraSuradnje(StudentHubDbContext db) => _db = db;

    public async Task<bool> SuSuradniciAsync(int korisnikA, int korisnikB)
    {
        if (korisnikA == korisnikB) return true;

        // Obrisani projekti se nigdje ne racunaju (soft delete, TIM4-186).
        var clanstva = _db.ClanoviTima.AsNoTracking().Where(c => !c.Projekt!.JeObrisan);

        // A je clan tima projekta kojeg B posjeduje ili je B u istom timu ...
        var aUBovomProjektu = await clanstva.AnyAsync(c =>
            c.KorisnikId == korisnikA &&
            (c.Projekt!.VlasnikId == korisnikB || c.Projekt.Tim.Any(t => t.KorisnikId == korisnikB)));
        if (aUBovomProjektu) return true;

        // ... ili je B clan tima projekta kojeg posjeduje A.
        return await clanstva.AnyAsync(c => c.KorisnikId == korisnikB && c.Projekt!.VlasnikId == korisnikA);
    }
}
