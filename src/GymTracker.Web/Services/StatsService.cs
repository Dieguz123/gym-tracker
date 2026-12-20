using GymTracker.Web.Data;
using GymTracker.Web.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GymTracker.Web.Services;

public class StatsService(IDbContextFactory<GymTrackerDbContext> dbFactory)
{
    /// <summary>1RM stimato con la formula di Epley: peso × (1 + reps / 30).</summary>
    public static double EstimateOneRepMax(double weightKg, int reps) =>
        reps <= 1 ? weightKg : weightKg * (1 + reps / 30.0);

    /// <summary>Lunedì della settimana che contiene <paramref name="date"/>.</summary>
    public static DateTime StartOfWeek(DateTime date)
    {
        var daysSinceMonday = ((int)date.DayOfWeek + 6) % 7;
        return date.Date.AddDays(-daysSinceMonday);
    }

    public async Task<List<ExerciseSessionStat>> GetExerciseHistoryAsync(int exerciseId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var sets = await db.SetEntries
            .Where(s => s.ExerciseId == exerciseId)
            .Select(s => new { s.WorkoutSessionId, s.WorkoutSession!.StartedAt, s.WeightKg, s.Reps })
            .ToListAsync();

        return sets
            .GroupBy(s => new { s.WorkoutSessionId, s.StartedAt })
            .Select(g =>
            {
                var top = g.OrderByDescending(s => s.WeightKg).ThenByDescending(s => s.Reps).First();
                return new ExerciseSessionStat(
                    g.Key.WorkoutSessionId,
                    g.Key.StartedAt,
                    g.Count(),
                    top.WeightKg,
                    top.Reps,
                    g.Max(s => EstimateOneRepMax(s.WeightKg, s.Reps)),
                    g.Sum(s => s.WeightKg * s.Reps));
            })
            .OrderBy(x => x.Date)
            .ToList();
    }

    /// <summary>
    /// Per ogni esercizio con almeno una serie: sessioni, carico massimo, miglior 1RM stimato
    /// e il miglior 1RM delle ultime <paramref name="recent"/> sessioni (per il mini-grafico).
    /// </summary>
    public async Task<Dictionary<int, ExerciseOverview>> GetExerciseOverviewAsync(int recent = 8)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var sets = await db.SetEntries
            .Select(s => new { s.ExerciseId, s.WorkoutSessionId, s.WorkoutSession!.StartedAt, s.WeightKg, s.Reps })
            .ToListAsync();

        return sets
            .GroupBy(s => s.ExerciseId)
            .ToDictionary(g => g.Key, g =>
            {
                var perSession = g
                    .GroupBy(s => new { s.WorkoutSessionId, s.StartedAt })
                    .OrderBy(x => x.Key.StartedAt)
                    .Select(x => x.Max(s => EstimateOneRepMax(s.WeightKg, s.Reps)))
                    .ToList();
                return new ExerciseOverview(
                    perSession.Count,
                    g.Max(s => s.WeightKg),
                    perSession.Max(),
                    perSession.TakeLast(recent).ToList());
            });
    }

    public async Task<List<PersonalRecord>> GetPersonalRecordsAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var sets = await db.SetEntries
            .Where(s => s.WeightKg > 0)
            .Select(s => new
            {
                s.ExerciseId,
                s.Exercise!.Name,
                s.Exercise.MuscleGroup,
                s.WorkoutSession!.StartedAt,
                s.WeightKg,
                s.Reps,
            })
            .ToListAsync();

        return sets
            .GroupBy(s => new { s.ExerciseId, s.Name, s.MuscleGroup })
            .Select(g =>
            {
                var heaviest = g.OrderByDescending(s => s.WeightKg).ThenByDescending(s => s.Reps)
                    .ThenBy(s => s.StartedAt).First();
                var bestE1Rm = g.OrderByDescending(s => EstimateOneRepMax(s.WeightKg, s.Reps))
                    .ThenBy(s => s.StartedAt).First();
                return new PersonalRecord(
                    g.Key.ExerciseId, g.Key.Name, g.Key.MuscleGroup,
                    heaviest.WeightKg, heaviest.Reps, heaviest.StartedAt,
                    EstimateOneRepMax(bestE1Rm.WeightKg, bestE1Rm.Reps), bestE1Rm.StartedAt);
            })
            .OrderBy(r => r.MuscleGroup).ThenBy(r => r.ExerciseName)
            .ToList();
    }

    /// <summary>Numero di serie per gruppo muscolare nelle ultime <paramref name="weeks"/> settimane (lun–dom).</summary>
    public async Task<WeeklySetsReport> GetWeeklySetsAsync(int weeks, DateTime today)
    {
        var from = StartOfWeek(today).AddDays(-7 * (weeks - 1));
        var weekStarts = Enumerable.Range(0, weeks).Select(i => from.AddDays(7 * i)).ToList();

        await using var db = await dbFactory.CreateDbContextAsync();
        var sets = await db.SetEntries
            .Where(s => s.WorkoutSession!.StartedAt >= from)
            .Select(s => new { s.Exercise!.MuscleGroup, s.WorkoutSession!.StartedAt })
            .ToListAsync();

        // Raggruppamento per settimana in memoria: SQLite non ha funzioni data comode da tradurre.
        var counts = sets
            .GroupBy(s => (s.MuscleGroup, Week: StartOfWeek(s.StartedAt)))
            .ToDictionary(g => g.Key, g => g.Count());

        var rows = Enum.GetValues<MuscleGroup>()
            .Select(m => new WeeklySetsRow(m, weekStarts.Select(w => counts.GetValueOrDefault((m, w))).ToList()))
            .ToList();

        return new WeeklySetsReport(weekStarts, rows);
    }
}
