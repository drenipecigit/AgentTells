using AgentTells.Dashboard;
using AgentTells.Dashboard.Security;
using Microsoft.AspNetCore.DataProtection;

// The dashboard: a read-only web page that shows the visits, scores and rows of one request log file.
// It reads the log file only (never the Shop), writes nothing, has no forms, no login and no cookies.
//
// Start: dotnet run --project src/AgentTells.Dashboard --no-launch-profile -- --Dashboard:LogPath=<path>

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Safety first: the dashboard must only listen on 127.0.0.1. This throws before anything starts listening.
// The log shows other people's requests, so it must never be reachable from another machine.
LocalOnlyGuard.ThrowIfNotLoopback(builder.Configuration);

// Which log file to show. Also checked before anything listens: no path, no start.
DashboardSettings settings = DashboardSettings.FromConfiguration(builder.Configuration, builder.Environment.ContentRootPath);
builder.Services.AddSingleton(settings);

// Razor Pages adds antiforgery, and antiforgery uses Data Protection keys. By default those keys are saved
// in the user profile, outside this project. In memory only: nothing is written to disk.
// Stryker disable once Statement : removing this line makes tests use a key folder outside the project
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();

builder.Services.AddRazorPages();

WebApplication app = builder.Build();

// First in the pipeline: only GET and HEAD, and the safety headers on every answer.
app.UseMiddleware<ReadOnlyRequestMiddleware>();

// The dashboard's own stylesheet from wwwroot (the only file there, a test checks it).
// AFTER the middleware on purpose: the stylesheet then gets the same 405 for other methods and the same
// safety headers as the page. Before it, the file would be answered without them.
app.UseStaticFiles();

app.MapRazorPages();

app.Run();
