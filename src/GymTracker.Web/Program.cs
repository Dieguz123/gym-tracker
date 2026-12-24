using System.Globalization;
using System.Threading.RateLimiting;
using GymTracker.Web.Components;
using GymTracker.Web.Components.Pages;
using GymTracker.Web.Data;
using GymTracker.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

// App personale in italiano: formati di date e numeri fissi, indipendenti dalla macchina che la ospita.
var italian = CultureInfo.GetCultureInfo("it-IT");
CultureInfo.DefaultThreadCurrentCulture = italian;
CultureInfo.DefaultThreadCurrentUICulture = italian;

var builder = WebApplication.CreateBuilder(args);

// In palestra il telefono si blocca tra una serie e l'altra e il websocket cade. Il server tiene in vita
// il circuito (lo stato della pagina) per 30 minuti invece dei 3 predefiniti: al rientro si riconnette
// e si riparte da dove si era, invece di ricaricare tutta la pagina. Con un solo utente la memoria non è un problema.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options =>
        options.DisconnectedCircuitRetentionPeriod = TimeSpan.FromMinutes(30));

// Database: in Blazor Server uno scope dura quanto il circuito, quindi usiamo una factory
// e creiamo un DbContext di breve durata per ogni operazione (il DbContext non è thread-safe).
var connectionString = builder.Configuration.GetConnectionString("GymTracker")
    ?? throw new InvalidOperationException("Connection string 'GymTracker' mancante.");

builder.Services.AddDbContextFactory<GymTrackerDbContext>(options =>
    options.UseSqlite(connectionString));

// Accesso: un solo utente, una sola password, cookie che dura sei mesi (rinnovato a ogni uso).
// Senza password configurata l'app non parte: meglio un errore all'avvio che un'app aperta a tutti.
if (string.IsNullOrEmpty(builder.Configuration[PasswordGate.ConfigKey]))
    throw new InvalidOperationException($"Password mancante: imposta '{PasswordGate.ConfigKey}' (variabile d'ambiente Auth__Password).");

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.ExpireTimeSpan = TimeSpan.FromDays(180);
        options.SlidingExpiration = true;
        options.Cookie.Name = "gym.auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    });
builder.Services.AddAuthorization();

// Le chiavi che cifrano il cookie vanno salvate su disco (nel volume, in produzione):
// altrimenti cambiano a ogni riavvio del container e bisogna rifare il login dopo ogni deploy.
if (builder.Configuration["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
{
    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(new DirectoryInfo(keysPath))
        .SetApplicationName("GymTracker");
}

// Contro i tentativi a raffica sulla password: 5 tentativi ogni 5 minuti per indirizzo IP.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(Login.LoginRateLimit, http =>
        HttpMethods.IsPost(http.Request.Method)
            ? RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(5) })
            : RateLimitPartition.GetNoLimiter("get"));
});

// Servizi applicativi: senza stato, tengono solo la factory. Scoped = uno per circuito.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ExerciseService>();
builder.Services.AddScoped<TemplateService>();
builder.Services.AddScoped<SessionService>();
builder.Services.AddScoped<StatsService>();
builder.Services.AddScoped<KneeService>();
builder.Services.AddScoped<CreatineService>();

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

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseAntiforgery();

app.MapStaticAssets();

app.MapPost("/logout", async (HttpContext http) =>
{
    await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/login");
}).DisableAntiforgery();

// Tutte le pagine (e la connessione SignalR di Blazor) richiedono l'accesso, tranne quelle con [AllowAnonymous].
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .RequireAuthorization();

app.Run();
