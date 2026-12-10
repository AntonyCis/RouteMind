using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using RouteMind.Api.Endpoints;
using RouteMind.Application;
using RouteMind.Application.Common.Interfaces;
using RouteMind.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add layers
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Enable AWS Lambda hosting (only activates in AWS Lambda; Kestrel runs locally)
builder.Services.AddAWSLambdaHosting(LambdaEventSource.HttpApi);

// Add JWT Authentication
var jwtSecret = builder.Configuration["Jwt:Secret"] ?? "RouteMind_Super_Secret_Key_For_Jwt_Auth_2026_Development_Key_Min_32_Bytes!";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "RouteMind";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "RouteMind-Clients";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

// Add API Explorer, JSON Options & CORS
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddCors(options =>
{
    var allowedOrigin = builder.Configuration["Cors:AllowedOrigin"];
    options.AddPolicy("AllowFrontend", policy =>
    {
        if (!string.IsNullOrWhiteSpace(allowedOrigin) && allowedOrigin != "*")
        {
            policy.WithOrigins("http://localhost:5173", "http://localhost:3000", allowedOrigin)
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .AllowCredentials();
        }
        else
        {
            policy.AllowAnyOrigin()
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        }
    });
});

var app = builder.Build();

app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();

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
app.MapAuthEndpoints();
app.MapFleetEndpoints();
app.MapOrderEndpoints();
app.MapRoutingEndpoints();
app.MapStorageEndpoints();
app.MapAnalyticsEndpoints();
app.MapSeedEndpoints();

app.Run();
