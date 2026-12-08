using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StudentHub.Web.Data;

namespace StudentHub.Tests;

/// <summary>
/// Ostali testovi grade bazu s EnsureCreated() iz modela, pa nikad ne izvrse migracije.
/// Ovdje se prolazi isti put kao pri pokretanju aplikacije (Migrate), da se uhvati
/// migracija koja se razlikuje od modela (EF tada baca PendingModelChangesWarning).
/// </summary>
public class MigracijeTesti
{
    private static StudentHubDbContext NovaBaza(SqliteConnection veza) =>
        new(new DbContextOptionsBuilder<StudentHubDbContext>().UseSqlite(veza).Options);

    [Fact]
    public void Migrate_PrimjenjujeSveMigracijeBezGreske()
    {
        using var veza = new SqliteConnection("DataSource=:memory:");
        veza.Open();
        using var db = NovaBaza(veza);

        db.Database.Migrate();   // baca ako migracije i model nisu usklađeni

        Assert.Empty(db.Database.GetPendingMigrations());
    }

    [Fact]
    public void Migrate_StvaraTablicuKojuModelOcekuje()
    {
        using var veza = new SqliteConnection("DataSource=:memory:");
        veza.Open();
        using var db = NovaBaza(veza);

        db.Database.Migrate();

        // Upit kroz DbSet puca ako migracija stvori tablicu pod drugim imenom.
        Assert.Empty(db.ZahtjeviZaObnovu.ToList());
        Assert.Empty(db.Korisnici.ToList());
    }
}
