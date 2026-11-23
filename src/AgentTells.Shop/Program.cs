using AgentTells.Shop.Data;
using AgentTells.Shop.Security;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Safety first: the Shop must only listen on 127.0.0.1. This throws before anything starts listening.
LocalOnlyGuard.ThrowIfNotLoopback(builder.Configuration);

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

// The login cookie and the antiforgery tokens are encrypted with Data Protection keys.
// By default the keys are saved in the user profile (%LOCALAPPDATA%), outside this project.
// Ephemeral keys live in memory only: nothing is written to disk, but a restart logs everyone out.
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();

// Built-in cookie login. The cookie holds an encrypted and signed ticket, not a plain customer id.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(ConfigureLoginCookie);

// Add services to the container.
builder.Services.AddRazorPages();

WebApplication app = builder.Build();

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
