using System.Globalization;
using GymTracker.Web.Components;
using GymTracker.Web.Data;
using GymTracker.Web.Services;
using Microsoft.EntityFrameworkCore;

// App personale in italiano: formati di date e numeri fissi, indipendenti dalla macchina che la ospita.
var italian = CultureInfo.GetCultureInfo("it-IT");
CultureInfo.DefaultThreadCurrentCulture = italian;
CultureInfo.DefaultThreadCurrentUICulture = italian;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Database: in Blazor Server uno scope dura quanto il circuito, quindi usiamo una factory
// e creiamo un DbContext di breve durata per ogni operazione (il DbContext non è thread-safe).
var connectionString = builder.Configuration.GetConnectionString("GymTracker")
    ?? throw new InvalidOperationException("Connection string 'GymTracker' mancante.");

builder.Services.AddDbContextFactory<GymTrackerDbContext>(options =>
    options.UseSqlite(connectionString));

// Servizi applicativi: senza stato, tengono solo la factory. Scoped = uno per circuito.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ExerciseService>();
builder.Services.AddScoped<TemplateService>();
builder.Services.AddScoped<SessionService>();
builder.Services.AddScoped<StatsService>();
builder.Services.AddScoped<KneeService>();

var app = builder.Build();

// Applica le migration all'avvio: comodo per un'app personale con SQLite (niente passaggi manuali al deploy).
await using (var db = await app.Services.GetRequiredService<IDbContextFactory<GymTrackerDbContext>>()
                 .CreateDbContextAsync())
{
    await db.Database.MigrateAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
