using GymTracker.Web.Data.Entities;
using GymTracker.Web.Services;

namespace GymTracker.Tests;

public class SessionServiceTests : IDisposable
{
    private readonly TestDb _db = new();
    private readonly FixedClock _clock = new(new DateTime(2026, 12, 20, 18, 0, 0));
    private readonly SessionService _sessions;

    private const int Bench = 1;
    private const int Incline = 2; // Panca inclinata manubri (seed)
    private const int Squat = 14;
    private const int LegPress = 15;

    public SessionServiceTests() => _sessions = new SessionService(_db, _clock);

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task Reschedule_to_yesterday_with_duration_concludes_the_session_and_moves_its_sets()
    {
        var id = await _sessions.StartAsync(null);
        _clock.Now = _clock.Now.AddMinutes(5);
        await _sessions.AddSetAsync(id, Bench, 80, 8);

        var yesterday = new DateTime(2026, 12, 19, 19, 30, 0);
        Assert.True(await _sessions.RescheduleAsync(id, yesterday, TimeSpan.FromMinutes(70)));

        var session = (await _sessions.GetAsync(id))!;
        Assert.Equal(yesterday, session.StartedAt);
        Assert.Equal(yesterday.AddMinutes(70), session.EndedAt);
        Assert.Equal(yesterday.AddMinutes(5), Assert.Single(session.Sets).LoggedAt);

        // Ora fa parte della storia di ieri: non è più la sessione in corso.
        Assert.Null(await _sessions.GetActiveAsync());
    }

    /// <summary>Scheda con panca e squat, e una sessione avviata da lì.</summary>
    private async Task<(int TemplateId, int SessionId, int BenchRow)> StartFromTemplate()
    {
        var templates = new TemplateService(_db);
        var templateId = await templates.CreateAsync("Push");
        var t = (await templates.GetAsync(templateId))!;
        t.Exercises.Add(new TemplateExercise { ExerciseId = Bench, TargetSets = 4 });
        t.Exercises.Add(new TemplateExercise { ExerciseId = Squat, TargetSets = 3 });
        await templates.SaveAsync(t);
        var benchRow = (await templates.GetAsync(templateId))!.Exercises.Single(x => x.ExerciseId == Bench).Id;
        return (templateId, await _sessions.StartAsync(templateId), benchRow);
    }

    [Fact]
    public async Task Swap_for_today_only_changes_the_session_not_the_template()
    {
        var (templateId, sessionId, benchRow) = await StartFromTemplate();

        Assert.True(await _sessions.SwapAsync(sessionId, benchRow, Incline, alsoInTemplate: false));

        var swap = Assert.Single((await _sessions.GetAsync(sessionId))!.Swaps);
        Assert.Equal((benchRow, Incline), (swap.TemplateExerciseId, swap.ExerciseId));
        var template = (await new TemplateService(_db).GetAsync(templateId))!;
        Assert.Contains(template.Exercises, x => x.ExerciseId == Bench);

        // Tornare all'esercizio originale toglie la sostituzione.
        Assert.True(await _sessions.SwapAsync(sessionId, benchRow, Bench, alsoInTemplate: false));
        Assert.Empty((await _sessions.GetAsync(sessionId))!.Swaps);
    }

    [Fact]
    public async Task Swap_also_in_template_updates_the_template_row()
    {
        var (templateId, sessionId, benchRow) = await StartFromTemplate();

        Assert.True(await _sessions.SwapAsync(sessionId, benchRow, Incline, alsoInTemplate: true));

        var row = (await new TemplateService(_db).GetAsync(templateId))!.Exercises.Single(x => x.Id == benchRow);
        Assert.Equal(Incline, row.ExerciseId);
        Assert.Equal(4, row.TargetSets); // l'obiettivo resta quello della riga
        Assert.Empty((await _sessions.GetAsync(sessionId))!.Swaps);
    }

    [Fact]
    public async Task Swap_is_refused_after_logging_sets_or_with_an_exercise_already_in_use()
    {
        var (_, sessionId, benchRow) = await StartFromTemplate();

        Assert.False(await _sessions.SwapAsync(sessionId, benchRow, Squat, alsoInTemplate: false)); // già nella scheda

        await _sessions.AddSetAsync(sessionId, LegPress, 120, 10);
        Assert.False(await _sessions.SwapAsync(sessionId, benchRow, LegPress, alsoInTemplate: false)); // già fatto oggi

        await _sessions.AddSetAsync(sessionId, Bench, 80, 8);
        Assert.False(await _sessions.SwapAsync(sessionId, benchRow, Incline, alsoInTemplate: false)); // panca già iniziata
    }

    [Fact]
    public async Task Reschedule_without_duration_keeps_the_session_live()
    {
        var id = await _sessions.StartAsync(null);
        var earlier = _clock.Now.AddMinutes(-40);

        Assert.True(await _sessions.RescheduleAsync(id, earlier, null));

        var session = (await _sessions.GetAsync(id))!;
        Assert.Equal(earlier, session.StartedAt);
        Assert.Null(session.EndedAt);
    }

    [Fact]
    public async Task Update_set_corrects_weight_and_reps_but_keeps_the_time()
    {
        var id = await _sessions.StartAsync(null);
        var set = await _sessions.AddSetAsync(id, Bench, 80, 8);
        _clock.Now = _clock.Now.AddMinutes(10);

        Assert.True(await _sessions.UpdateSetAsync(set.Id, 82.5, 6));

        var saved = Assert.Single((await _sessions.GetAsync(id))!.Sets);
        Assert.Equal((82.5, 6, set.LoggedAt), (saved.WeightKg, saved.Reps, saved.LoggedAt));
    }

    [Theory]
    [InlineData(-1, 8)]    // peso negativo
    [InlineData(80, 0)]    // zero ripetizioni
    [InlineData(1200, 8)]  // fuori scala
    public async Task Update_set_rejects_invalid_values(double weight, int reps)
    {
        var id = await _sessions.StartAsync(null);
        var set = await _sessions.AddSetAsync(id, Bench, 80, 8);

        Assert.False(await _sessions.UpdateSetAsync(set.Id, weight, reps));
        Assert.Equal(80, Assert.Single((await _sessions.GetAsync(id))!.Sets).WeightKg);
    }

    [Fact]
    public async Task Update_set_of_a_missing_set_returns_false() =>
        Assert.False(await _sessions.UpdateSetAsync(999, 80, 8));

    [Theory]
    [InlineData(120, 120)]
    [InlineData(5, 15)]     // sotto il minimo
    [InlineData(900, 600)]  // sopra il massimo
    public async Task Rest_is_saved_on_the_exercise_within_limits(int requested, int expected)
    {
        var exercises = new ExerciseService(_db);
        Assert.Equal(90, (await exercises.GetAsync(Bench))!.RestSeconds); // valore iniziale dalla migration

        Assert.Equal(expected, await exercises.SetRestAsync(Bench, requested));
        Assert.Equal(expected, (await exercises.GetAsync(Bench))!.RestSeconds);
    }

    [Theory]
    [InlineData(10, 60)]   // inizio nel futuro
    [InlineData(-60, 0)]   // durata nulla
    [InlineData(-60, 800)] // più di 12 ore
    public async Task Reschedule_rejects_invalid_times(int startOffsetMinutes, int durationMinutes)
    {
        var id = await _sessions.StartAsync(null);
        var original = (await _sessions.GetAsync(id))!.StartedAt;

        var ok = await _sessions.RescheduleAsync(id, _clock.Now.AddMinutes(startOffsetMinutes), TimeSpan.FromMinutes(durationMinutes));

        Assert.False(ok);
        Assert.Equal(original, (await _sessions.GetAsync(id))!.StartedAt);
    }
}
