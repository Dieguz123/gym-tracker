using GymTracker.Web.Data.Entities;

namespace GymTracker.Web.Data;

/// <summary>Esercizi iniziali, inseriti dalla prima migration (HasData).</summary>
internal static class SeedData
{
    public static readonly Exercise[] Exercises =
    [
        new() { Id = 1, Name = "Panca piana bilanciere", MuscleGroup = MuscleGroup.Petto },
        new() { Id = 2, Name = "Panca inclinata manubri", MuscleGroup = MuscleGroup.Petto },
        new() { Id = 3, Name = "Croci ai cavi", MuscleGroup = MuscleGroup.Petto },
        new() { Id = 4, Name = "Trazioni alla sbarra", MuscleGroup = MuscleGroup.Schiena },
        new() { Id = 5, Name = "Lat machine", MuscleGroup = MuscleGroup.Schiena },
        new() { Id = 6, Name = "Rematore bilanciere", MuscleGroup = MuscleGroup.Schiena },
        new() { Id = 7, Name = "Pulley basso", MuscleGroup = MuscleGroup.Schiena },
        new() { Id = 8, Name = "Military press", MuscleGroup = MuscleGroup.Spalle },
        new() { Id = 9, Name = "Alzate laterali", MuscleGroup = MuscleGroup.Spalle },
        new() { Id = 10, Name = "Curl bilanciere", MuscleGroup = MuscleGroup.Bicipiti },
        new() { Id = 11, Name = "Curl manubri", MuscleGroup = MuscleGroup.Bicipiti },
        new() { Id = 12, Name = "Pushdown ai cavi", MuscleGroup = MuscleGroup.Tricipiti },
        new() { Id = 13, Name = "French press", MuscleGroup = MuscleGroup.Tricipiti },
        new() { Id = 14, Name = "Squat", MuscleGroup = MuscleGroup.Quadricipiti },
        new() { Id = 15, Name = "Leg press", MuscleGroup = MuscleGroup.Quadricipiti },
        new() { Id = 16, Name = "Leg extension", MuscleGroup = MuscleGroup.Quadricipiti },
        new() { Id = 17, Name = "Stacco rumeno", MuscleGroup = MuscleGroup.Femorali },
        new() { Id = 18, Name = "Leg curl", MuscleGroup = MuscleGroup.Femorali },
        new() { Id = 19, Name = "Hip thrust", MuscleGroup = MuscleGroup.Glutei },
        new() { Id = 20, Name = "Calf raise in piedi", MuscleGroup = MuscleGroup.Polpacci },
        new() { Id = 21, Name = "Plank", MuscleGroup = MuscleGroup.Addome },
        new() { Id = 22, Name = "Crunch ai cavi", MuscleGroup = MuscleGroup.Addome },
    ];
}
