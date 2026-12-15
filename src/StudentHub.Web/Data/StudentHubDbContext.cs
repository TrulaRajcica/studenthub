using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Models;

namespace StudentHub.Web.Data;

public class StudentHubDbContext : DbContext
{
    public StudentHubDbContext(DbContextOptions<StudentHubDbContext> options) : base(options) { }

    public DbSet<Korisnik> Korisnici => Set<Korisnik>();
    public DbSet<Vjestina> Vjestine => Set<Vjestina>();
    public DbSet<KorisnikVjestina> KorisnikVjestine => Set<KorisnikVjestina>();
    public DbSet<Kategorija> Kategorije => Set<Kategorija>();
    public DbSet<Tag> Tagovi => Set<Tag>();
    public DbSet<ProjektTag> ProjektTagovi => Set<ProjektTag>();
    public DbSet<Projekt> Projekti => Set<Projekt>();
    public DbSet<Feedback> Feedbackovi => Set<Feedback>();
    public DbSet<OdgovorNaFeedback> OdgovoriNaFeedback => Set<OdgovorNaFeedback>();
    public DbSet<Oglas> Oglasi => Set<Oglas>();
    public DbSet<OglasVjestina> OglasVjestine => Set<OglasVjestina>();
    public DbSet<Ponuda> Ponude => Set<Ponuda>();
    public DbSet<ClanTima> ClanoviTima => Set<ClanTima>();
    public DbSet<Tehnologija> Tehnologije => Set<Tehnologija>();
    public DbSet<ProjektTehnologija> ProjektTehnologije => Set<ProjektTehnologija>();
    public DbSet<DemoMaterijal> Materijali => Set<DemoMaterijal>();
    public DbSet<ZahtjevZaObnovuLozinke> ZahtjeviZaObnovu => Set<ZahtjevZaObnovuLozinke>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // --- jedinstvenost ---
        b.Entity<Korisnik>().HasIndex(k => k.Email).IsUnique();
        b.Entity<Vjestina>().HasIndex(v => v.Naziv).IsUnique();
        b.Entity<Kategorija>().HasIndex(k => k.Naziv).IsUnique();
        b.Entity<Tag>().HasIndex(t => t.Naziv).IsUnique();
        b.Entity<Tehnologija>().HasIndex(t => t.Naziv).IsUnique();

        // poveznice za obnovu lozinke (TIM4-188): token se trazi po sazetku, pa mora biti jedinstven
        b.Entity<ZahtjevZaObnovuLozinke>().HasIndex(z => z.TokenHash).IsUnique();
        b.Entity<ZahtjevZaObnovuLozinke>()
            .HasOne(z => z.Korisnik).WithMany()
            .HasForeignKey(z => z.KorisnikId).OnDelete(DeleteBehavior.Cascade);

        // jedan korisnik = jedan feedback po projektu
        // Jedan feedback po korisniku po projektu (TIM4-100), ali samo medu neobrisanima:
        // nakon soft deletea (TIM4-144) korisnik smije ostaviti novi feedback na isti projekt.
        b.Entity<Feedback>()
            .HasIndex(f => new { f.ProjektId, f.AutorId })
            .IsUnique()
            .HasFilter("\"JeObrisan\" = 0");

        // Jedna AKTIVNA ponuda po kandidatu na istom oglasu (TIM4-68, TIM4-76).
        // Filtar je bitan: nakon povlacenja (Povucena) ili odbijanja kandidat se smije
        // ponovno prijaviti, inace bi mu baza to zauvijek zabranila.
        // Status je u bazi tekst (vidi HasConversion<string> nize), pa se i filtar pise tekstom.
        b.Entity<Ponuda>()
            .HasIndex(p => new { p.OglasId, p.KandidatId })
            .IsUnique()
            .HasFilter("\"Status\" = 'NaCekanju'");

        // isti korisnik je clan tima projekta samo jednom
        b.Entity<ClanTima>().HasIndex(c => new { c.ProjektId, c.KorisnikId }).IsUnique();

        // --- vezne tablice M:N ---
        b.Entity<KorisnikVjestina>().HasKey(x => new { x.KorisnikId, x.VjestinaId });
        b.Entity<ProjektTag>().HasKey(x => new { x.ProjektId, x.TagId });
        b.Entity<OglasVjestina>().HasKey(x => new { x.OglasId, x.VjestinaId });
        b.Entity<ProjektTehnologija>().HasKey(x => new { x.ProjektId, x.TehnologijaId });

        b.Entity<DemoMaterijal>()
            .HasOne(m => m.Projekt).WithMany(p => p.Materijali)
            .HasForeignKey(m => m.ProjektId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<DemoMaterijal>().Property(m => m.Tip).HasConversion<string>().HasMaxLength(20);

        // --- ponasanje pri brisanju ---
        b.Entity<Projekt>()
            .HasOne(p => p.Vlasnik).WithMany(k => k.Projekti)
            .HasForeignKey(p => p.VlasnikId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<Feedback>()
            .HasOne(f => f.Projekt).WithMany(p => p.Feedbackovi)
            .HasForeignKey(f => f.ProjektId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<Feedback>()
            .HasOne(f => f.Autor).WithMany(k => k.Feedbackovi)
            .HasForeignKey(f => f.AutorId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<OdgovorNaFeedback>()
            .HasOne(o => o.Feedback).WithMany(f => f.Odgovori)
            .HasForeignKey(o => o.FeedbackId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<OdgovorNaFeedback>()
            .HasOne(o => o.Autor).WithMany()
            .HasForeignKey(o => o.AutorId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<Ponuda>()
            .HasOne(p => p.Kandidat).WithMany(k => k.Ponude)
            .HasForeignKey(p => p.KandidatId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<ClanTima>()
            .HasOne(c => c.Korisnik).WithMany(k => k.Clanstva)
            .HasForeignKey(c => c.KorisnikId).OnDelete(DeleteBehavior.Restrict);

        // --- preciznost ---
        b.Entity<Projekt>().Property(p => p.ProsjecnaOcjena).HasPrecision(3, 2);

        // --- enumi kao tekst u bazi, citljivije pri pregledu ---
        b.Entity<Korisnik>().Property(k => k.Uloga).HasConversion<string>().HasMaxLength(20);
        b.Entity<Korisnik>().Property(k => k.VidljivostProfila).HasConversion<string>().HasMaxLength(20);
        b.Entity<Korisnik>().Property(k => k.VidljivostEmaila).HasConversion<string>().HasMaxLength(20);
        b.Entity<Korisnik>().Property(k => k.VidljivostVjestina).HasConversion<string>().HasMaxLength(20);
        b.Entity<Korisnik>().Property(k => k.VidljivostProjekata).HasConversion<string>().HasMaxLength(20);
        b.Entity<Projekt>().Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
        b.Entity<Oglas>().Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
        b.Entity<Ponuda>().Property(p => p.Status).HasConversion<string>().HasMaxLength(20);

        base.OnModelCreating(b);
    }
}
