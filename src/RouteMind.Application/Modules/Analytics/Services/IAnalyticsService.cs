using RouteMind.Application.Common.Models;
using RouteMind.Application.Modules.Analytics.DTOs;

namespace RouteMind.Application.Modules.Analytics.Services;

public interface IAnalyticsService
{
    Task<Result<DashboardMetricsDto>> GetOverviewAsync(
        DateTime? fromUtc = null,
        DateTime? toUtc = null,
        CancellationToken ct = default);
}
