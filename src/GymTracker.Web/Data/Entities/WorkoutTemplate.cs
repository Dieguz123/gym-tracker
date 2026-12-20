using System.ComponentModel.DataAnnotations;

namespace GymTracker.Web.Data.Entities;

/// <summary>Una scheda di allenamento (es. "Push", "Gambe").</summary>
public class WorkoutTemplate
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Il nome è obbligatorio.")]
    [StringLength(100, ErrorMessage = "Massimo 100 caratteri.")]
    public string Name { get; set; } = "";

    [StringLength(500, ErrorMessage = "Massimo 500 caratteri.")]
    public string? Notes { get; set; }

    public List<TemplateExercise> Exercises { get; set; } = [];
}
