using GymTracker.Web.Data.Entities;
using GymTracker.Web.Services;

namespace GymTracker.Tests;

public class StatsServiceTests : IDisposable
{
    private readonly TestDb _db = new();
    private readonly FixedClock _clock = new(new DateTime(2026, 12, 14, 18, 0, 0)); // lunedì
    private readonly SessionService _sessions;
    private readonly StatsService _stats;

    private const int Bench = 1;  // Petto (seed)
    private const int Squat = 14; // Quadricipiti (seed)

    public StatsServiceTests()
    {
        _sessions = new SessionService(_db, _clock);
        _stats = new StatsService(_db);
    }

    public void Dispose() => _db.Dispose();

    [Theory]
    [InlineData(100, 1, 100)]
    [InlineData(100, 10, 133.333)]
    [InlineData(60, 5, 70)]
    public void EstimateOneRepMax_uses_Epley(double weight, int reps, double expected) =>
        Assert.Equal(expected, StatsService.EstimateOneRepMax(weight, reps), 3);

    [Theory]
    [InlineData("2026-12-14", "2026-12-14")] // lunedì
    [InlineData("2026-12-17", "2026-12-14")] // giovedì
    [InlineData("2026-12-20", "2026-12-14")] // domenica
    public void StartOfWeek_returns_monday(string date, string expected) =>
        Assert.Equal(DateTime.Parse(expected), StatsService.StartOfWeek(DateTime.Parse(date).AddHours(19)));

    [Fact]
    public async Task WeeklySets_counts_sets_per_muscle_group_and_week()
    {
        await LogSession(new DateTime(2026, 12, 8), (Bench, 80, 8), (Bench, 80, 8));   // settimana precedente
        await LogSession(new DateTime(2026, 12, 15), (Bench, 80, 8), (Squat, 100, 5)); // questa settimana
        await LogSession(new DateTime(2026, 12, 20), (Squat, 100, 5), (Squat, 100, 5));

        var report = await _stats.GetWeeklySetsAsync(2, new DateTime(2026, 12, 20));

        Assert.Equal([new DateTime(2026, 12, 7), new DateTime(2026, 12, 14)], report.WeekStarts);
        Assert.Equal([2, 1], report.Rows.Single(r => r.MuscleGroup == MuscleGroup.Petto).SetsPerWeek);
        Assert.Equal([0, 3], report.Rows.Single(r => r.MuscleGroup == MuscleGroup.Quadricipiti).SetsPerWeek);
    }

    [Fact]
    public async Task PersonalRecords_pick_heaviest_set_and_best_estimated_max()
    {
        await LogSession(new DateTime(2026, 12, 1), (Bench, 100, 1));
        await LogSession(new DateTime(2026, 12, 8), (Bench, 90, 8)); // 1RM stimato 114

        var pr = Assert.Single(await _stats.GetPersonalRecordsAsync());

        Assert.Equal(100, pr.HeaviestKg);
        Assert.Equal(new DateTime(2026, 12, 1), pr.HeaviestDate);
        Assert.Equal(114, pr.BestE1RmKg, 3);
        Assert.Equal(new DateTime(2026, 12, 8), pr.BestE1RmDate);
    }

    [Fact]
    public async Task GetPrevious_returns_sets_of_latest_earlier_session_only()
    {
        await LogSession(new DateTime(2026, 12, 1), (Bench, 70, 10));
        await LogSession(new DateTime(2026, 12, 8), (Bench, 80, 8), (Bench, 80, 7));
        var current = await LogSession(new DateTime(2026, 12, 15), (Bench, 82.5, 8));

        var previous = await _sessions.GetPreviousAsync(current, new DateTime(2026, 12, 15), [Bench, Squat]);

        var bench = previous[Bench];
        Assert.Equal(new DateTime(2026, 12, 8), bench.Date);
        Assert.Equal([new SetValue(80, 8), new SetValue(80, 7)], bench.Sets);
        Assert.False(previous.ContainsKey(Squat));
    }

    [Fact]
    public async Task Summaries_report_active_session_and_recent_list()
    {
        var finished = await LogSession(new DateTime(2026, 12, 8), (Bench, 80, 8), (Bench, 80, 8));
        await _sessions.FinishAsync(finished);
        var open = await LogSession(new DateTime(2026, 12, 15), (Squat, 100, 5));

        var active = await _sessions.GetActiveAsync();
        var recent = await _sessions.GetRecentAsync(5);

        Assert.Equal(open, active!.Id);
        Assert.Equal([open, finished], recent.Select(s => s.Id));
        Assert.Equal(1280, recent[1].VolumeKg);
    }

    [Fact]
    public async Task ExerciseOverview_summarizes_sessions_max_and_recent_trend()
    {
        await LogSession(new DateTime(2026, 12, 1), (Bench, 80, 5), (Bench, 70, 10)); // migliore: 70×10 = 93,3
        await LogSession(new DateTime(2026, 12, 8), (Bench, 85, 3));                  // 93,5
        await LogSession(new DateTime(2026, 12, 15), (Squat, 100, 5));

        var overview = await _stats.GetExerciseOverviewAsync(recent: 8);

        var bench = overview[Bench];
        Assert.Equal(2, bench.SessionCount);
        Assert.Equal(85, bench.MaxKg);
        Assert.Equal(93.5, bench.BestE1RmKg, 3);
        Assert.Equal([93.333, 93.5], bench.RecentE1RmKg.Select(v => Math.Round(v, 3)));
        Assert.Equal(1, overview[Squat].SessionCount);
    }

    [Fact]
    public async Task TemplateOverview_reports_groups_target_sets_and_usage()
    {
        var templates = new TemplateService(_db);
        var id = await templates.CreateAsync("Push");
        var push = (await templates.GetAsync(id))!;
        push.Exercises.Add(new TemplateExercise { ExerciseId = Bench, TargetSets = 4 });
        push.Exercises.Add(new TemplateExercise { ExerciseId = Squat, TargetSets = 3 });
        await templates.SaveAsync(push);
        await LogSession(new DateTime(2026, 12, 1), id, (Bench, 80, 8));
        await LogSession(new DateTime(2026, 12, 8), id, (Bench, 80, 8));

        var t = Assert.Single(await templates.GetOverviewAsync());

        Assert.Equal(2, t.ExerciseCount);
        Assert.Equal(7, t.TotalSets);
        Assert.Equal([MuscleGroup.Petto, MuscleGroup.Quadricipiti], t.MuscleGroups);
        Assert.Equal(new DateTime(2026, 12, 8), t.LastUsed);
        Assert.Equal(2, t.TimesUsed);
    }

    private Task<int> LogSession(DateTime at, params (int ExerciseId, double Kg, int Reps)[] sets) =>
        LogSession(at, null, sets);

    private async Task<int> LogSession(DateTime at, int? templateId, params (int ExerciseId, double Kg, int Reps)[] sets)
    {
        _clock.Now = at;
        var id = await _sessions.StartAsync(templateId);
        foreach (var s in sets)
            await _sessions.AddSetAsync(id, s.ExerciseId, s.Kg, s.Reps);
        return id;
    }
}
