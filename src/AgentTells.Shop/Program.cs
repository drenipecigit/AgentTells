using AgentTells.Shop.Security;

var builder = WebApplication.CreateBuilder(args);

// Safety first: the Shop must only listen on 127.0.0.1. This throws before anything starts listening.
LocalOnlyGuard.ThrowIfNotLoopback(builder.Configuration);

// Add services to the container.
builder.Services.AddRazorPages();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();

// Makes Program visible to the tests (WebApplicationFactory<Program>).
public partial class Program { }
