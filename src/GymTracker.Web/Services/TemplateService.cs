using GymTracker.Web.Data;
using GymTracker.Web.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GymTracker.Web.Services;

public class TemplateService(IDbContextFactory<GymTrackerDbContext> dbFactory)
{
    public async Task<List<TemplateSummary>> GetAllAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.WorkoutTemplates
            .OrderBy(t => t.Name)
            .Select(t => new TemplateSummary(t.Id, t.Name, t.Exercises.Count))
            .ToListAsync();
    }

    public async Task<WorkoutTemplate?> GetAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.WorkoutTemplates.AsNoTracking()
            .Include(t => t.Exercises.OrderBy(x => x.Position))
            .ThenInclude(x => x.Exercise)
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<int> CreateAsync(string name)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var template = new WorkoutTemplate { Name = name.Trim() };
        db.WorkoutTemplates.Add(template);
        await db.SaveChangesAsync();
        return template.Id;
    }

    /// <summary>Salva nome, note e righe della scheda. Le righe vengono sostituite in blocco, nell'ordine ricevuto.</summary>
    public async Task SaveAsync(WorkoutTemplate model)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var template = await db.WorkoutTemplates
            .Include(t => t.Exercises)
            .FirstAsync(t => t.Id == model.Id);

        template.Name = model.Name.Trim();
        template.Notes = model.Notes;

        db.TemplateExercises.RemoveRange(template.Exercises);
        db.TemplateExercises.AddRange(model.Exercises.Select((x, i) => new TemplateExercise
        {
            WorkoutTemplateId = template.Id,
            ExerciseId = x.ExerciseId,
            Position = i,
            TargetSets = x.TargetSets,
            RepsMin = Math.Min(x.RepsMin, x.RepsMax),
            RepsMax = Math.Max(x.RepsMin, x.RepsMax),
        }));

        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var template = await db.WorkoutTemplates.FindAsync(id);
        if (template is null) return;
        // Remove + SaveChanges (non ExecuteDelete) così EF applica il SetNull sulle sessioni.
        db.WorkoutTemplates.Remove(template);
        await db.SaveChangesAsync();
    }
}
