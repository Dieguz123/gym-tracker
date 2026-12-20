namespace GymTracker.Web.Data.Entities;

/// <summary>Un allenamento svolto. EndedAt null = sessione ancora in corso.</summary>
public class WorkoutSession
{
    public int Id { get; set; }

    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }

    /// <summary>Scheda di partenza (facoltativa: esistono sessioni libere).</summary>
    public int? WorkoutTemplateId { get; set; }
    public WorkoutTemplate? WorkoutTemplate { get; set; }

    public string? Notes { get; set; }

    public List<SetEntry> Sets { get; set; } = [];

    /// <summary>Esercizi della scheda sostituiti solo per questa sessione.</summary>
    public List<SessionSwap> Swaps { get; set; } = [];
}
