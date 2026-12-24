using GymTracker.Web.Data;
using GymTracker.Web.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GymTracker.Web.Services;

public class SessionService(IDbContextFactory<GymTrackerDbContext> dbFactory, TimeProvider clock)
{
    public async Task<int> StartAsync(int? templateId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var session = new WorkoutSession
        {
            StartedAt = clock.GetLocalNow().DateTime,
            WorkoutTemplateId = templateId,
        };
        db.WorkoutSessions.Add(session);
        await db.SaveChangesAsync();
        return session.Id;
    }

    public async Task<SessionSummary?> GetActiveAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        // Filtro e ordinamento PRIMA della proiezione: EF non sa tradurre in SQL le proprietà di un record costruito.
        return await ToSummaries(db.WorkoutSessions
                .Where(s => s.EndedAt == null)
                .OrderByDescending(s => s.StartedAt))
            .FirstOrDefaultAsync();
    }

    public async Task<List<SessionSummary>> GetRecentAsync(int? take = null)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var query = ToSummaries(db.WorkoutSessions.OrderByDescending(s => s.StartedAt));
        if (take is not null)
            query = query.Take(take.Value);
        return await query.ToListAsync();
    }

    public async Task<WorkoutSession?> GetAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.WorkoutSessions.AsNoTracking()
            .Include(s => s.Sets.OrderBy(x => x.Id)).ThenInclude(x => x.Exercise)
            .Include(s => s.Swaps).ThenInclude(x => x.Exercise)
            .Include(s => s.WorkoutTemplate).ThenInclude(t => t!.Exercises.OrderBy(x => x.Position))
            .ThenInclude(x => x.Exercise)
            .AsSplitQuery()
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<SetEntry> AddSetAsync(int sessionId, int exerciseId, double weightKg, int reps)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var set = new SetEntry
        {
            WorkoutSessionId = sessionId,
            ExerciseId = exerciseId,
            WeightKg = weightKg,
            Reps = reps,
            LoggedAt = clock.GetLocalNow().DateTime,
        };
        db.SetEntries.Add(set);
        await db.SaveChangesAsync();
        return set;
    }

    public async Task DeleteSetAsync(int setId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.SetEntries.Where(s => s.Id == setId).ExecuteDeleteAsync();
    }

    /// <summary>Corregge peso e ripetizioni di una serie già registrata. L'orario resta quello originale.</summary>
    public async Task<bool> UpdateSetAsync(int setId, double weightKg, int reps)
    {
        if (!IsValidSet(weightKg, reps)) return false;
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.SetEntries.Where(s => s.Id == setId)
            .ExecuteUpdateAsync(u => u
                .SetProperty(s => s.WeightKg, weightKg)
                .SetProperty(s => s.Reps, reps)) == 1;
    }

    /// <summary>Gli stessi limiti della pagina: 0 kg è il corpo libero.</summary>
    public static bool IsValidSet(double weightKg, int reps) =>
        weightKg is >= 0 and <= 1000 && reps is >= 1 and <= 200;

    public async Task SaveNotesAsync(int sessionId, string? notes)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.WorkoutSessions.Where(s => s.Id == sessionId)
            .ExecuteUpdateAsync(u => u.SetProperty(s => s.Notes, notes));
    }

    public async Task FinishAsync(int sessionId)
    {
        var now = clock.GetLocalNow().DateTime;
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.WorkoutSessions.Where(s => s.Id == sessionId)
            .ExecuteUpdateAsync(u => u.SetProperty(s => s.EndedAt, now));
    }

    public async Task ReopenAsync(int sessionId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.WorkoutSessions.Where(s => s.Id == sessionId)
            .ExecuteUpdateAsync(u => u.SetProperty(s => s.EndedAt, (DateTime?)null));
    }

    /// <summary>
    /// Sostituisce l'esercizio di una riga della scheda con un altro (es. macchina occupata).
    /// Solo per questa sessione, oppure anche nella scheda (<paramref name="alsoInTemplate"/>), così vale dalle prossime volte.
    /// Si può fare solo finché su quella riga non ci sono serie, e non con un esercizio già presente.
    /// </summary>
    public async Task<bool> SwapAsync(int sessionId, int templateExerciseId, int exerciseId, bool alsoInTemplate)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var session = await db.WorkoutSessions
            .Include(s => s.Swaps)
            .Include(s => s.WorkoutTemplate).ThenInclude(t => t!.Exercises)
            .FirstOrDefaultAsync(s => s.Id == sessionId);
        var row = session?.WorkoutTemplate?.Exercises.FirstOrDefault(x => x.Id == templateExerciseId);
        if (session is null || row is null || !await db.Exercises.AnyAsync(e => e.Id == exerciseId))
            return false;

        var swap = session.Swaps.FirstOrDefault(x => x.TemplateExerciseId == templateExerciseId);
        var current = swap?.ExerciseId ?? row.ExerciseId;
        var setIds = await db.SetEntries.Where(s => s.WorkoutSessionId == sessionId).Select(s => s.ExerciseId).ToListAsync();
        if (setIds.Contains(current))
            return false;

        // Già in uso: in un'altra riga della scheda (com'è o sostituita) o tra le serie di oggi.
        var inUse = session.WorkoutTemplate!.Exercises.Where(x => x.Id != templateExerciseId)
            .Select(x => session.Swaps.FirstOrDefault(s => s.TemplateExerciseId == x.Id)?.ExerciseId ?? x.ExerciseId)
            .Concat(setIds);
        if (inUse.Contains(exerciseId))
            return false;

        if (alsoInTemplate)
        {
            row.ExerciseId = exerciseId;
            if (swap is not null) db.SessionSwaps.Remove(swap);
        }
        else if (exerciseId == row.ExerciseId)
        {
            if (swap is not null) db.SessionSwaps.Remove(swap); // tornato all'originale
        }
        else if (swap is not null)
            swap.ExerciseId = exerciseId;
        else
            db.SessionSwaps.Add(new SessionSwap { WorkoutSessionId = sessionId, TemplateExerciseId = templateExerciseId, ExerciseId = exerciseId });

        await db.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// Sposta la sessione a un altro inizio, per registrare un allenamento fatto in un altro momento.
    /// Con <paramref name="duration"/> la sessione risulta conclusa (fine = inizio + durata); senza, resta in corso.
    /// Gli orari delle serie si spostano dello stesso intervallo, così l'ordine resta quello reale.
    /// </summary>
    public async Task<bool> RescheduleAsync(int sessionId, DateTime start, TimeSpan? duration)
    {
        var now = clock.GetLocalNow().DateTime;
        if (start > now || duration is { } d && (d <= TimeSpan.Zero || d > TimeSpan.FromHours(12)))
            return false;

        await using var db = await dbFactory.CreateDbContextAsync();
        // Le serie si caricano e si spostano in memoria: SQLite non sa sommare un TimeSpan a una data in SQL.
        // Sono poche decine di righe, e un solo SaveChanges le salva tutte in una transazione.
        var session = await db.WorkoutSessions.Include(s => s.Sets).FirstOrDefaultAsync(s => s.Id == sessionId);
        if (session is null) return false;

        var shift = start - session.StartedAt;
        session.StartedAt = start;
        session.EndedAt = duration is { } dur ? start + dur : null;
        foreach (var set in session.Sets)
            set.LoggedAt += shift;

        await db.SaveChangesAsync();
        return true;
    }

    public async Task DeleteAsync(int sessionId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var session = await db.WorkoutSessions.FindAsync(sessionId);
        if (session is null) return;
        db.WorkoutSessions.Remove(session); // cascade sulle serie
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Per ogni esercizio, le serie dell'ultima sessione precedente a <paramref name="before"/>
    /// in cui è stato fatto (escludendo la sessione corrente).
    /// </summary>
    public async Task<Dictionary<int, PreviousPerformance>> GetPreviousAsync(
        int currentSessionId, DateTime before, IEnumerable<int> exerciseIds)
    {
        var ids = exerciseIds.Distinct().ToList();
        if (ids.Count == 0) return [];

        await using var db = await dbFactory.CreateDbContextAsync();

        // 1) Per ogni esercizio, la data dell'ultima sessione precedente (GROUP BY in SQL).
        var lastSessions = await db.SetEntries
            .Where(s => ids.Contains(s.ExerciseId)
                        && s.WorkoutSessionId != currentSessionId
                        && s.WorkoutSession!.StartedAt < before)
            .GroupBy(s => s.ExerciseId)
            .Select(g => new { ExerciseId = g.Key, StartedAt = g.Max(s => s.WorkoutSession!.StartedAt) })
            .ToListAsync();
        if (lastSessions.Count == 0) return [];

        // 2) Le serie di quelle sessioni.
        var dates = lastSessions.Select(x => x.StartedAt).Distinct().ToList();
        var sets = await db.SetEntries
            .Where(s => ids.Contains(s.ExerciseId) && dates.Contains(s.WorkoutSession!.StartedAt))
            .OrderBy(s => s.Id)
            .Select(s => new { s.ExerciseId, s.WorkoutSession!.StartedAt, s.WeightKg, s.Reps })
            .ToListAsync();

        return lastSessions.ToDictionary(
            x => x.ExerciseId,
            x => new PreviousPerformance(
                x.StartedAt,
                sets.Where(s => s.ExerciseId == x.ExerciseId && s.StartedAt == x.StartedAt)
                    .Select(s => new SetValue(s.WeightKg, s.Reps))
                    .ToList()));
    }

    private static IQueryable<SessionSummary> ToSummaries(IQueryable<WorkoutSession> query) =>
        query.Select(s => new SessionSummary(
            s.Id,
            s.StartedAt,
            s.EndedAt,
            s.WorkoutTemplate != null ? s.WorkoutTemplate.Name : null,
            s.Sets.Count,
            s.Sets.Sum(x => x.WeightKg * x.Reps)));
}
