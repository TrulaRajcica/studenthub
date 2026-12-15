namespace StudentHub.Web.Services.Projekti.Uredivanje;

/// <summary>
/// Zahtjev za izmjenu postojeceg projekta (TIM4-55), neovisan o obrascu i o bazi.
///
/// Oblikovni obrazac: BUILDER (kreacijski).
/// Problem: izmjena projekta ima vise polja koja se ne mijenjaju uvijek sva, pa bi
/// konstruktor s pet parametara bio nepregledan i lako bi se zamijenio redoslijed.
/// Rjesenje: zahtjev se gradi korak po korak imenovanim metodama, a tek
/// <see cref="Graditelj.Sagradi"/> provjerava je li slozen do kraja i vraca
/// nepromjenjiv objekt. Poslovna pravila nad sadrzajem provjeravaju se poslije,
/// u pravilima izmjene, da graditelj ostane bez ovisnosti o bazi.
/// </summary>
public sealed class IzmjenaProjekta
{
    public int ProjektId { get; }
    public int VlasnikId { get; }
    public string Naziv { get; }
    public string Opis { get; }
    public int KategorijaId { get; }

    private IzmjenaProjekta(int projektId, int vlasnikId, string naziv, string opis, int kategorijaId)
    {
        ProjektId = projektId;
        VlasnikId = vlasnikId;
        Naziv = naziv;
        Opis = opis;
        KategorijaId = kategorijaId;
    }

    /// <summary>Pocetak gradnje: projekt i vlasnik su jedino sto se zna odmah.</summary>
    public static Graditelj Za(int projektId, int vlasnikId) => new(projektId, vlasnikId);

    public sealed class Graditelj
    {
        private readonly int _projektId;
        private readonly int _vlasnikId;

        private string? _naziv;
        private string? _opis;
        private int? _kategorijaId;

        internal Graditelj(int projektId, int vlasnikId)
        {
            _projektId = projektId;
            _vlasnikId = vlasnikId;
        }

        public Graditelj SNazivom(string? naziv)
        {
            _naziv = naziv?.Trim();
            return this;
        }

        public Graditelj SOpisom(string? opis)
        {
            _opis = opis?.Trim();
            return this;
        }

        public Graditelj UKategoriji(int kategorijaId)
        {
            _kategorijaId = kategorijaId;
            return this;
        }

        /// <summary>
        /// Provjera na kraju, kako obrazac i nalaze: ovdje se hvata zaboravljen korak
        /// u kodu, a ne pogresan unos korisnika (to rade pravila izmjene).
        /// </summary>
        public IzmjenaProjekta Sagradi()
        {
            if (_projektId <= 0) throw new InvalidOperationException("Izmjena bez projekta.");
            if (_vlasnikId <= 0) throw new InvalidOperationException("Izmjena bez vlasnika.");
            if (string.IsNullOrWhiteSpace(_naziv)) throw new InvalidOperationException("Izmjena bez naziva: nedostaje SNazivom().");
            if (string.IsNullOrWhiteSpace(_opis)) throw new InvalidOperationException("Izmjena bez opisa: nedostaje SOpisom().");
            if (_kategorijaId is null) throw new InvalidOperationException("Izmjena bez kategorije: nedostaje UKategoriji().");

            return new IzmjenaProjekta(_projektId, _vlasnikId, _naziv, _opis, _kategorijaId.Value);
        }
    }
}
