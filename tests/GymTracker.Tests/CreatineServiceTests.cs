using GymTracker.Web.Services;

namespace GymTracker.Tests;

public class CreatineServiceTests : IDisposable
{
    private readonly TestDb _db = new();
    private readonly FixedClock _clock = new(new DateTime(2026, 12, 20, 9, 0, 0));
    private readonly CreatineService _creatine;

    private static readonly DateOnly Today = new(2026, 12, 20);

    public CreatineServiceTests() => _creatine = new CreatineService(_db, _clock);

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task Set_saves_one_answer_per_day_and_null_clears_it()
    {
        await _creatine.SetAsync(Today, true);
        await _creatine.SetAsync(Today, false);   // cambio idea: sovrascrive, non duplica
        await _creatine.SetAsync(Today.AddDays(-1), true);
        await _creatine.SetAsync(Today.AddDays(-2), true);
        await _creatine.SetAsync(Today.AddDays(-2), null);

        var days = await _creatine.GetAsync(Today.AddDays(-7), Today);

        Assert.Equal(2, days.Count);
        Assert.False(days[Today]);
        Assert.True(days[Today.AddDays(-1)]);
    }

    [Fact]
    public async Task Set_refuses_future_days()
    {
        Assert.False(await _creatine.SetAsync(Today.AddDays(1), true));
        Assert.Empty(await _creatine.GetAsync(Today, Today.AddDays(1)));
    }

    [Fact]
    public void Streak_counts_consecutive_days_and_waits_for_today()
    {
        var days = new Dictionary<DateOnly, bool>
        {
            [Today.AddDays(-1)] = true,
            [Today.AddDays(-2)] = true,
            [Today.AddDays(-3)] = false,
            [Today.AddDays(-4)] = true,
        };

        Assert.Equal(2, CreatineService.Streak(days, Today));          // oggi non ancora risposto

        days[Today] = true;
        Assert.Equal(3, CreatineService.Streak(days, Today));

        days[Today] = false;
        Assert.Equal(0, CreatineService.Streak(days, Today));          // oggi saltata: serie interrotta
    }
}
