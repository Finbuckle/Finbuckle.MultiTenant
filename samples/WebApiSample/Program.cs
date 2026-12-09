using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.AspNetCore.Extensions;
using Finbuckle.MultiTenant.Extensions;
using Microsoft.AspNetCore.Mvc;
using WebApiSample;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Configure MultiTenant to use our AppTenantInfo class with the base path strategy and in-memory store.
var tenantList = SampleHelper.BuildTenantList();
builder.Services.AddMultiTenant<AppTenantInfo,Guid>()
    .WithBasePathStrategy()
    .WithInMemoryStore();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var tenantManager = scope.ServiceProvider.GetRequiredService<TenantManager<AppTenantInfo,Guid>>();
    foreach (var tenant in tenantList)
        await tenantManager.AddAsync(tenant);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Add the MultiTenant middleware.
app.UseMultiTenant<Guid>();

// Define summaries in English, French, and German.
var summaries = new Dictionary<string, string[]>
{
    ["en"] = ["Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"],
    ["fr"] = ["Glacial", "Vivifiant", "Frais", "Froid", "Doux", "Chaud", "Clément", "Très chaud", "Accablant", "Brûlant"],
    ["de"] = ["Eiskalt", "Frisch", "Kühl", "Kalt", "Mild", "Warm", "Lau", "Heiß", "Schwül", "Glühend"]
};

// Return weather with the summaries in the tenant's preferred language.
app.MapGet("/{__tenant__}/weatherforecast", (string __tenant__, HttpContext http) =>
{
    // Note: the __tenant__ route parameter isn't used here, but the route needs it. Routing matches the full path,
    // including the tenant segment, before the base path strategy moves that segment into the path base.
    // It also documents the tenant segment in the OpenAPI document.
    
    // Get the current tenant.
    var tenant = http.GetTenantInfo<AppTenantInfo, Guid>();
    
    // Set language to the tenant's preferred or default to english.
    var language = tenant?.PreferredLanguage ?? "en";
    
    var selectedSummaries = summaries[language];
    var forecast = Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            selectedSummaries[Random.Shared.Next(selectedSummaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

app.Run();


namespace WebApiSample
{
    record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
    {
        public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
    }
}
