using GymTracker.Web.Data.Entities;

namespace GymTracker.Web.Services;

public record TemplateSummary(int Id, string Name, int ExerciseCount);

public record SessionSummary(
    int Id, DateTime StartedAt, DateTime? EndedAt, string? TemplateName, int SetCount, double VolumeKg)
{
    public TimeSpan? Duration => EndedAt - StartedAt;
}

public record SetValue(double WeightKg, int Reps);

/// <summary>Le serie fatte per un esercizio nell'ultima sessione precedente.</summary>
public record PreviousPerformance(DateTime Date, IReadOnlyList<SetValue> Sets);

public record ExerciseSessionStat(
    int SessionId, DateTime Date, int SetCount, double TopWeightKg, int RepsAtTopWeight,
    double BestE1RmKg, double VolumeKg);

public record PersonalRecord(
    int ExerciseId, string ExerciseName, MuscleGroup MuscleGroup,
    double HeaviestKg, int HeaviestReps, DateTime HeaviestDate,
    double BestE1RmKg, DateTime BestE1RmDate);

public record WeeklySetsRow(MuscleGroup MuscleGroup, IReadOnlyList<int> SetsPerWeek);

public record WeeklySetsReport(IReadOnlyList<DateTime> WeekStarts, IReadOnlyList<WeeklySetsRow> Rows);

/// <summary>Scheda con i dati per la card: gruppi muscolari, serie previste e uso nel tempo.</summary>
public record TemplateOverview(
    int Id, string Name, int ExerciseCount, int TotalSets,
    IReadOnlyList<MuscleGroup> MuscleGroups, DateTime? LastUsed, int TimesUsed);

/// <summary>Riassunto di un esercizio per la lista: sessioni, carico massimo, 1RM e andamento recente.</summary>
public record ExerciseOverview(int SessionCount, double MaxKg, double BestE1RmKg, IReadOnlyList<double> RecentE1RmKg);
