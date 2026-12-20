using GymTracker.Web.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GymTracker.Web.Data;

/// <summary>
/// Punto di accesso al database: rappresenta una "unit of work" con SQLite.
/// Le opzioni (provider, connection string) arrivano dalla DI tramite il costruttore primario.
/// </summary>
public class GymTrackerDbContext(DbContextOptions<GymTrackerDbContext> options) : DbContext(options)
{
    public DbSet<Exercise> Exercises => Set<Exercise>();
    public DbSet<WorkoutTemplate> WorkoutTemplates => Set<WorkoutTemplate>();
    public DbSet<TemplateExercise> TemplateExercises => Set<TemplateExercise>();
    public DbSet<WorkoutSession> WorkoutSessions => Set<WorkoutSession>();
    public DbSet<SetEntry> SetEntries => Set<SetEntry>();
    public DbSet<KneeNote> KneeNotes => Set<KneeNote>();
    public DbSet<CreatineDay> CreatineDays => Set<CreatineDay>();
    public DbSet<SessionSwap> SessionSwaps => Set<SessionSwap>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Exercise>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Notes).HasMaxLength(500);
            e.HasIndex(x => x.Name).IsUnique();
            // Enum salvato come testo: il DB resta leggibile e riordinare l'enum non corrompe i dati.
            e.Property(x => x.MuscleGroup).HasConversion<string>().HasMaxLength(30);
            e.HasData(SeedData.Exercises);
        });

        modelBuilder.Entity<WorkoutTemplate>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Notes).HasMaxLength(500);
            e.HasMany(x => x.Exercises)
                .WithOne(x => x.WorkoutTemplate)
                .HasForeignKey(x => x.WorkoutTemplateId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TemplateExercise>(e =>
        {
            e.HasOne(x => x.Exercise)
                .WithMany()
                .HasForeignKey(x => x.ExerciseId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<WorkoutSession>(e =>
        {
            e.HasIndex(x => x.StartedAt);
            // Cancellare una scheda non deve cancellare lo storico.
            e.HasOne(x => x.WorkoutTemplate)
                .WithMany()
                .HasForeignKey(x => x.WorkoutTemplateId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasMany(x => x.Sets)
                .WithOne(x => x.WorkoutSession)
                .HasForeignKey(x => x.WorkoutSessionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SetEntry>(e =>
        {
            e.HasIndex(x => x.ExerciseId);
            e.HasOne(x => x.Exercise)
                .WithMany()
                .HasForeignKey(x => x.ExerciseId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<KneeNote>(e =>
        {
            e.HasIndex(x => x.Date);
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Context).HasMaxLength(100);
            e.Property(x => x.Notes).HasMaxLength(1000);
        });

        modelBuilder.Entity<CreatineDay>(e => e.HasKey(x => x.Date));

        modelBuilder.Entity<SessionSwap>(e =>
        {
            // Una sola sostituzione per riga di scheda in ogni sessione.
            e.HasIndex(x => new { x.WorkoutSessionId, x.TemplateExerciseId }).IsUnique();
            e.HasOne(x => x.WorkoutSession).WithMany(x => x.Swaps)
                .HasForeignKey(x => x.WorkoutSessionId).OnDelete(DeleteBehavior.Cascade);
            // Se la riga sparisce dalla scheda, la sostituzione non ha più senso.
            e.HasOne(x => x.TemplateExercise).WithMany()
                .HasForeignKey(x => x.TemplateExerciseId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Exercise).WithMany()
                .HasForeignKey(x => x.ExerciseId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
