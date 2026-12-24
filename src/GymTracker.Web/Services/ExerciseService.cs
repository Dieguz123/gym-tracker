using GymTracker.Web.Data;
using GymTracker.Web.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GymTracker.Web.Services;

public class ExerciseService(IDbContextFactory<GymTrackerDbContext> dbFactory)
{
    public async Task<List<Exercise>> GetAllAsync(bool includeArchived = false)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var list = await db.Exercises.AsNoTracking()
            .Where(e => includeArchived || !e.IsArchived)
            .ToListAsync();
        // Ordinamento in memoria per seguire l'ordine dell'enum (nel DB è salvato come testo).
        return list.OrderBy(e => e.MuscleGroup).ThenBy(e => e.Name).ToList();
    }

    public async Task<Exercise?> GetAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Exercises.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
    }

    /// <summary>Crea o aggiorna. Ritorna un messaggio d'errore, o null se è andato tutto bene.</summary>
    public async Task<string?> SaveAsync(Exercise exercise)
    {
        exercise.Name = exercise.Name.Trim();
        await using var db = await dbFactory.CreateDbContextAsync();

        var lowered = exercise.Name.ToLower();
        var duplicate = await db.Exercises
            .AnyAsync(e => e.Id != exercise.Id && e.Name.ToLower() == lowered);
        if (duplicate)
            return $"Esiste già un esercizio chiamato \"{exercise.Name}\".";

        if (exercise.Id == 0)
            db.Exercises.Add(exercise);
        else
            db.Exercises.Update(exercise);

        await db.SaveChangesAsync();
        return null;
    }

    /// <summary>Imposta il recupero dell'esercizio, riportato nei limiti consentiti. Ritorna il valore salvato.</summary>
    public async Task<int> SetRestAsync(int id, int seconds)
    {
        seconds = Math.Clamp(seconds, Exercise.MinRestSeconds, Exercise.MaxRestSeconds);
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.Exercises.Where(e => e.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.RestSeconds, seconds));
        return seconds;
    }

    public async Task SetArchivedAsync(int id, bool archived)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.Exercises.Where(e => e.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.IsArchived, archived));
    }

    /// <summary>Cancella solo se l'esercizio non è mai stato usato; altrimenti ritorna false.</summary>
    public async Task<bool> DeleteAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var used = await db.SetEntries.AnyAsync(s => s.ExerciseId == id)
                   || await db.TemplateExercises.AnyAsync(t => t.ExerciseId == id);
        if (used)
            return false;

        await db.Exercises.Where(e => e.Id == id).ExecuteDeleteAsync();
        return true;
    }
}
