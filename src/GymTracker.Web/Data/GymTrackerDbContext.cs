using Microsoft.EntityFrameworkCore;

namespace GymTracker.Web.Data;

/// <summary>
/// Punto di accesso al database: rappresenta una "unit of work" con SQLite.
/// Le opzioni (provider, connection string) arrivano dalla DI tramite il costruttore primario.
/// </summary>
public class GymTrackerDbContext(DbContextOptions<GymTrackerDbContext> options) : DbContext(options)
{
    // Le DbSet<T> per le entità arrivano al punto 2 (modello dati).

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // Configurazione delle relazioni (Fluent API) al punto 2.
    }
}
