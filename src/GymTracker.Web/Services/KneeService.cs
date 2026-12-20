using System.Globalization;
using System.Text;
using GymTracker.Web.Data;
using GymTracker.Web.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GymTracker.Web.Services;

public class KneeService(IDbContextFactory<GymTrackerDbContext> dbFactory)
{
    public async Task<List<KneeNote>> GetAsync(DateTime? from = null)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.KneeNotes.AsNoTracking()
            .Where(n => from == null || n.Date >= from)
            .OrderByDescending(n => n.Date)
            .ToListAsync();
    }

    public async Task SaveAsync(KneeNote note)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        if (note.Id == 0)
            db.KneeNotes.Add(note);
        else
            db.KneeNotes.Update(note);
        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.KneeNotes.Where(n => n.Id == id).ExecuteDeleteAsync();
    }

    /// <summary>Testo semplice da incollare in un messaggio (es. al fisioterapista).</summary>
    public static string BuildSummary(IReadOnlyCollection<KneeNote> notes, DateTime from, DateTime to)
    {
        var it = CultureInfo.GetCultureInfo("it-IT");
        var sb = new StringBuilder();
        sb.AppendLine($"Diario ginocchio dal {from:dd/MM/yyyy} al {to:dd/MM/yyyy}");

        if (notes.Count == 0)
        {
            sb.AppendLine("Nessun evento registrato.");
            return sb.ToString();
        }

        var byKind = notes.GroupBy(n => n.Kind)
            .OrderBy(g => g.Key)
            .Select(g => $"{g.Key.ToString().ToLower()}: {g.Count()}");
        var avg = notes.Average(n => n.Intensity).ToString("0.0", it);
        sb.AppendLine($"Eventi: {notes.Count} ({string.Join(", ", byKind)}) · intensità media {avg}/10");
        sb.AppendLine();

        foreach (var n in notes.OrderBy(n => n.Date))
        {
            sb.Append($"- {n.Date.ToString("ddd dd/MM HH:mm", it)} · {n.Kind} · {n.Intensity}/10");
            if (!string.IsNullOrWhiteSpace(n.Context)) sb.Append($" · {n.Context.Trim()}");
            if (!string.IsNullOrWhiteSpace(n.Notes)) sb.Append($" — {n.Notes.Trim()}");
            sb.AppendLine();
        }

        return sb.ToString();
    }
}
