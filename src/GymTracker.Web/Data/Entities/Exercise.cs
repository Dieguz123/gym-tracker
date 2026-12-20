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

    /// <summary>Un esercizio già usato nello storico non si cancella: si archivia.</summary>
    public bool IsArchived { get; set; }
}
