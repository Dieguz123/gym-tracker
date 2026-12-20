using GymTracker.Web.Data;
using GymTracker.Web.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GymTracker.Web.Services;

public class CreatineService(IDbContextFactory<GymTrackerDbContext> dbFactory, TimeProvider clock)
{
    public DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    /// <summary>Le risposte nell'intervallo, per giorno: true = presa, false = non presa; i giorni senza risposta mancano.</summary>
    public async Task<Dictionary<DateOnly, bool>> GetAsync(DateOnly from, DateOnly to)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.CreatineDays.AsNoTracking()
            .Where(d => d.Date >= from && d.Date <= to)
            .ToDictionaryAsync(d => d.Date, d => d.Taken);
    }

    /// <summary>Salva la risposta del giorno; null la cancella (torna "non risposto"). Niente risposte per il futuro.</summary>
    public async Task<bool> SetAsync(DateOnly date, bool? taken)
    {
        if (date > Today) return false;

        await using var db = await dbFactory.CreateDbContextAsync();
        var day = await db.CreatineDays.FindAsync(date);
        if (taken is null)
        {
            if (day is not null) db.CreatineDays.Remove(day);
        }
        else if (day is null)
            db.CreatineDays.Add(new CreatineDay { Date = date, Taken = taken.Value });
        else
            day.Taken = taken.Value;

        await db.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// Giorni consecutivi di creatina presa fino a oggi. Se oggi non hai ancora risposto
    /// la serie parte da ieri: non si interrompe solo perché la giornata non è finita.
    /// </summary>
    public static int Streak(IReadOnlyDictionary<DateOnly, bool> days, DateOnly today)
    {
        var day = days.ContainsKey(today) ? today : today.AddDays(-1);
        var count = 0;
        while (days.TryGetValue(day, out var taken) && taken)
        {
            count++;
            day = day.AddDays(-1);
        }
        return count;
    }
}
