using AgentTells.Shop.Data;
using AgentTells.Shop.Security;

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

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
