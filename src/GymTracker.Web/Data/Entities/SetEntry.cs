namespace GymTracker.Web.Data.Entities;

/// <summary>Una serie: esercizio, peso e ripetizioni. L'ordine è dato dall'Id.</summary>
public class SetEntry
{
    public int Id { get; set; }

    public int WorkoutSessionId { get; set; }
    public WorkoutSession? WorkoutSession { get; set; }

    public int ExerciseId { get; set; }
    public Exercise? Exercise { get; set; }

    public double WeightKg { get; set; }
    public int Reps { get; set; }

    public DateTime LoggedAt { get; set; }
}
