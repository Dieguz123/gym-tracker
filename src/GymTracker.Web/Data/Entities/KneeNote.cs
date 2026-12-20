using System.ComponentModel.DataAnnotations;

namespace GymTracker.Web.Data.Entities;

public enum KneeEventKind
{
    Cedimento,
    Fastidio,
    Dolore,
    Gonfiore,
    Nota
}

/// <summary>Voce del diario del ginocchio.</summary>
public class KneeNote
{
    public int Id { get; set; }

    public DateTime Date { get; set; } = DateTime.Now;

    public KneeEventKind Kind { get; set; } = KneeEventKind.Fastidio;

    [Range(0, 10, ErrorMessage = "Intensità tra 0 e 10.")]
    public int Intensity { get; set; } = 3;

    /// <summary>Cosa stavi facendo (es. "squat", "scale").</summary>
    [StringLength(100, ErrorMessage = "Massimo 100 caratteri.")]
    public string? Context { get; set; }

    [StringLength(1000, ErrorMessage = "Massimo 1000 caratteri.")]
    public string? Notes { get; set; }
}
