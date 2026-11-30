using RouteMind.Api.Endpoints;
using RouteMind.Application;
using RouteMind.Application.Common.Interfaces;
using RouteMind.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add layers
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Add API Explorer & CORS
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://localhost:3000")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

var app = builder.Build();

app.UseCors("AllowFrontend");

app.MapGet("/", (ICurrentTenantService tenantService) => Results.Ok(new
{
    Service = "RouteMind API",
    Version = "1.0.0",
    Runtime = Environment.Version.ToString(),
    Status = "Healthy",
    ActiveTenantId = tenantService.TenantId?.ToString() ?? "None (Global)",
    ActiveTenantSlug = tenantService.TenantSlug ?? "None",
    TimestampUtc = DateTime.UtcNow
}));

app.MapGet("/health", () => Results.Ok(new { status = "UP" }));

// Map Modules
app.MapFleetEndpoints();
app.MapOrderEndpoints();
app.MapRoutingEndpoints();
app.MapStorageEndpoints();
app.MapSeedEndpoints();

app.Run();
