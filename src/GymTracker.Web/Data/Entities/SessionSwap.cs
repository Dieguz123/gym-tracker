namespace GymTracker.Web.Data.Entities;

/// <summary>
/// In questa sessione, l'esercizio di una riga della scheda è stato sostituito con un altro
/// (es. macchina occupata). Vale solo per la sessione: la scheda resta com'è.
/// </summary>
public class SessionSwap
{
    public int Id { get; set; }

    public int WorkoutSessionId { get; set; }
    public WorkoutSession? WorkoutSession { get; set; }

    public int TemplateExerciseId { get; set; }
    public TemplateExercise? TemplateExercise { get; set; }

    public int ExerciseId { get; set; }
    public Exercise? Exercise { get; set; }
}
