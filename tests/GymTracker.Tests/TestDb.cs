using GymTracker.Web.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace GymTracker.Tests;

/// <summary>
/// SQLite in memoria: il database vive finché la connessione resta aperta,
/// quindi la teniamo aperta per tutta la durata del test e la condividiamo fra i DbContext.
/// Usare SQLite vero (e non il provider InMemory) fa girare le stesse query tradotte in SQL dell'app.
/// </summary>
public sealed class TestDb : IDbContextFactory<GymTrackerDbContext>, IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly DbContextOptions<GymTrackerDbContext> _options;

    public TestDb()
    {
        _connection.Open();
        _options = new DbContextOptionsBuilder<GymTrackerDbContext>().UseSqlite(_connection).Options;
        using var db = CreateDbContext();
        db.Database.Migrate();
    }

    public GymTrackerDbContext CreateDbContext() => new(_options);

    public void Dispose() => _connection.Dispose();
}

/// <summary>Orologio fisso per test deterministici.</summary>
public sealed class FixedClock(DateTime now) : TimeProvider
{
    public DateTime Now { get; set; } = now;
    public override DateTimeOffset GetUtcNow() => new(Now.ToUniversalTime());
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Local;
}
