namespace StudentHub.Web.Services.Pohrana;

/// <summary>Jedna spremljena datoteka: javni URL, izvorni naziv i velicina u bajtovima.</summary>
public record SpremljenaDatoteka(string Url, string NazivDatoteke, long Velicina);

/// <summary>
/// Vanjski sustav za pohranu datoteka (sekundarni akter iz use case modela).
/// Aplikacija zna samo za ovo sucelje, pa se lokalni disk kasnije moze zamijeniti
/// cloud pohranom bez ijedne izmjene u servisima i kontrolerima (DIP).
/// Koriste ga materijali projekta (TIM4-61) i profilne slike (TIM4-6).
/// </summary>
public interface IPohranaDatoteka
{
    /// <summary>Sprema sadrzaj i vraca javni URL. Mapa je logicka pretinac, npr. "materijali".</summary>
    Task<SpremljenaDatoteka> SpremiAsync(Stream sadrzaj, string izvorniNaziv, string mapa);

    /// <summary>Brise datoteku po URL-u koji je vratio <see cref="SpremiAsync"/>. Nepostojeca se tiho preskace.</summary>
    Task ObrisiAsync(string url);
}
