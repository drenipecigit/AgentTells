using AgentTells.Shop.Data;
using AgentTells.Shop.RequestLogging;
using AgentTells.Shop.Security;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Safety first: the Shop must only listen on 127.0.0.1. This throws before anything starts listening.
LocalOnlyGuard.ThrowIfNotLoopback(builder.Configuration);

// The lab holes may only be turned on from the command line, never by a forgotten environment variable.
LabFlagSourceGuard.ThrowIfSetByEnvironment(Environment.GetEnvironmentVariables());

// Load the static-asset file map (the obj/ folders) in every environment, not only in Development.
// Without it, Production can't find the pre-compressed .gz files or the scoped CSS and sends empty files.
builder.WebHost.UseStaticWebAssets();

// The database comes after the guard, so a refused start never creates a database file.
string databasePath = ShopDatabase.GetDatabasePath(builder.Configuration, builder.Environment.ContentRootPath);
string connectionString = ShopDatabase.MakeConnectionString(databasePath);
ShopDatabase.EnsureCreatedAndSeeded(connectionString);

// One repository for the whole app. It opens a new connection for every call.
ProductRepository repository = new ProductRepository(connectionString);
builder.Services.AddSingleton(repository);
builder.Services.AddSingleton(new CustomerRepository(connectionString));
builder.Services.AddSingleton(new OrderRepository(connectionString));

// The request log: its own SQLite file, separate from shop.db. Also after the guard, so a refused
// start never creates a log file. If the file can't be created, the app does not start.
string logDatabasePath = RequestLogDatabase.GetDatabasePath(builder.Configuration, builder.Environment.ContentRootPath);
string logConnectionString = ShopDatabase.MakeConnectionString(logDatabasePath);
RequestLogDatabase.EnsureCreated(logConnectionString);
builder.Services.AddSingleton(new RequestLogWriter(logConnectionString));

// The lab switch. Read once, here, after the guard: turning it on never changes where the app listens.
LabSettings labSettings = LabSettings.FromConfiguration(builder.Configuration);
builder.Services.AddSingleton(labSettings);

// The login cookie and the antiforgery tokens are encrypted with Data Protection keys.
// By default the keys are saved in the user profile (%LOCALAPPDATA%), outside this project.
// Ephemeral keys live in memory only: nothing is written to disk, but a restart logs everyone out.
// Mutation testing must never remove this line: without it, the test run would use the key folder
// in the user profile, outside this project. DataProtectionTests checks it instead.
// Stryker disable once Statement : removing this line makes tests use a key folder outside the project
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();

// Built-in cookie login. The cookie holds an encrypted and signed ticket, not a plain customer id.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(ConfigureLoginCookie);

// Add services to the container.
// The admin page only gets an address in lab mode. With the flag off, /admin does not exist.
LabOnlyAdminRoute adminRoute = new LabOnlyAdminRoute(labSettings);
builder.Services.AddRazorPages(adminRoute.AddTo);

WebApplication app = builder.Build();

// Make it impossible to miss that the deliberate holes are open. The message does not say
// where the holes are, so the log doesn't hand them to whoever reads it.
if (labSettings.VulnerabilitiesEnabled)
{
    app.Logger.LogWarning("VULNERABLE MODE ON: the lab holes are open. Run only on 127.0.0.1, only for an experiment.");
}

// The request log goes FIRST in the pipeline, so every request the app handles is logged:
// pages, static files, 404s, redirects, failed logins, and (in Production) the error page.
// Not logged: requests the host filter refuses with 400. That filter is added by the framework
// before everything in this file, so those requests never get here.
app.UseMiddleware<RequestLogMiddleware>();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

// Authentication reads the login cookie. It must come before authorization, which uses the result.
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();

// Settings for the login cookie.
static void ConfigureLoginCookie(CookieAuthenticationOptions options)
{
    options.Cookie.Name = "AgentTells.Login";
    // JavaScript on the page can't read the cookie.
    options.Cookie.HttpOnly = true;
    // The browser doesn't send the cookie with requests started from other sites.
    options.Cookie.SameSite = SameSiteMode.Strict;
    // The lab runs on http://127.0.0.1, so "Always" (https only) would break the login.
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.ExpireTimeSpan = TimeSpan.FromHours(1);
    // Not logged in -> sent here.
    options.LoginPath = "/login";
    options.LogoutPath = "/logout";
}
