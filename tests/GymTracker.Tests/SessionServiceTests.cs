using GymTracker.Web.Services;

namespace GymTracker.Tests;

public class SessionServiceTests : IDisposable
{
    private readonly TestDb _db = new();
    private readonly FixedClock _clock = new(new DateTime(2026, 12, 20, 18, 0, 0));
    private readonly SessionService _sessions;

    private const int Bench = 1;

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
