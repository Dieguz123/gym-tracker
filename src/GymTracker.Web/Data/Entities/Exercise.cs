using System.ComponentModel.DataAnnotations;

namespace GymTracker.Web.Data.Entities;

public class Exercise
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Il nome è obbligatorio.")]
    [StringLength(100, ErrorMessage = "Massimo 100 caratteri.")]
    public string Name { get; set; } = "";

    public MuscleGroup MuscleGroup { get; set; }

    [StringLength(500, ErrorMessage = "Massimo 500 caratteri.")]
    public string? Notes { get; set; }

    /// <summary>Recupero tra una serie e l'altra, in secondi: il timer in sessione parte da qui.</summary>
    [Range(MinRestSeconds, MaxRestSeconds, ErrorMessage = "Recupero tra 15 e 600 secondi.")]
    public int RestSeconds { get; set; } = DefaultRestSeconds;

    public const int DefaultRestSeconds = 90;
    public const int MinRestSeconds = 15;
    public const int MaxRestSeconds = 600;

    /// <summary>Un esercizio già usato nello storico non si cancella: si archivia.</summary>
    public bool IsArchived { get; set; }
}
