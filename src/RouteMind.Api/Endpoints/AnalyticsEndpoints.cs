using RouteMind.Application.Modules.Analytics.Services;

namespace RouteMind.Api.Endpoints;

public static class AnalyticsEndpoints
{
    public static IEndpointRouteBuilder MapAnalyticsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/analytics")
                       .WithTags("Analytics & Reports");

        group.MapGet("/overview", async (
            DateTime? fromUtc,
            DateTime? toUtc,
            IAnalyticsService service,
            CancellationToken ct) =>
        {
            var result = await service.GetOverviewAsync(fromUtc, toUtc, ct);
            return Results.Ok(result.Value);
        })
        .WithName("GetAnalyticsOverview")
        .WithSummary("Obtener KPIs operativos, utilización de flota y rendimiento de conductores");

        return app;
    }
}
