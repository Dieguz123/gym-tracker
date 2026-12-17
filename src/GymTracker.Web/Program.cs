using GymTracker.Web.Components;
using GymTracker.Web.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Database: in Blazor Server uno scope dura quanto il circuito, quindi usiamo una factory
// e creiamo un DbContext di breve durata per ogni operazione (il DbContext non è thread-safe).
var connectionString = builder.Configuration.GetConnectionString("GymTracker")
    ?? throw new InvalidOperationException("Connection string 'GymTracker' mancante.");

builder.Services.AddDbContextFactory<GymTrackerDbContext>(options =>
    options.UseSqlite(connectionString));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
