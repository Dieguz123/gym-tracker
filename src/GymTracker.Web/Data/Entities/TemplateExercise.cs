using System.ComponentModel.DataAnnotations;

namespace GymTracker.Web.Data.Entities;

/// <summary>Riga di una scheda: esercizio, ordine e obiettivo serie × ripetizioni.</summary>
public class TemplateExercise
{
    public int Id { get; set; }

    public int WorkoutTemplateId { get; set; }
    public WorkoutTemplate? WorkoutTemplate { get; set; }

    public int ExerciseId { get; set; }
    public Exercise? Exercise { get; set; }

    public int Position { get; set; }

    [Range(1, 20, ErrorMessage = "Serie tra 1 e 20.")]
    public int TargetSets { get; set; } = 3;

    [Range(1, 100, ErrorMessage = "Ripetizioni tra 1 e 100.")]
    public int RepsMin { get; set; } = 8;

    [Range(1, 100, ErrorMessage = "Ripetizioni tra 1 e 100.")]
    public int RepsMax { get; set; } = 10;
}
