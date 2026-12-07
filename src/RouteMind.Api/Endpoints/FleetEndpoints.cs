using RouteMind.Application.Modules.Fleet.DTOs;
using RouteMind.Application.Modules.Fleet.Services;
using RouteMind.Domain.Enums;

namespace RouteMind.Api.Endpoints;

public static class FleetEndpoints
{
    public static IEndpointRouteBuilder MapFleetEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/fleet")
                       .WithTags("Fleet Management");

        // --- Vehículos ---
        group.MapPost("/vehicles", async (CreateVehicleRequest request, IFleetService service, CancellationToken ct) =>
        {
            var result = await service.RegisterVehicleAsync(request, ct);
            if (!result.IsSuccess)
            {
                return result.ValidationErrors.Count > 0
                    ? Results.ValidationProblem(result.ValidationErrors.ToDictionary(e => "Error", _ => result.ValidationErrors.ToArray()))
                    : Results.BadRequest(new { error = result.Error });
            }

            return Results.Created($"/api/v1/fleet/vehicles/{result.Value!.Id}", result.Value);
        })
        .WithName("RegisterVehicle")
        .WithSummary("Registrar un nuevo vehículo en la flota");

        group.MapGet("/vehicles", async (VehicleStatus? status, IFleetService service, CancellationToken ct) =>
        {
            var result = await service.GetVehiclesAsync(status, ct);
            return Results.Ok(result.Value);
        })
        .WithName("GetVehicles")
        .WithSummary("Listar vehículos del inquilino activo");

        group.MapPut("/vehicles/{id:guid}", async (Guid id, UpdateVehicleRequest request, IFleetService service, CancellationToken ct) =>
        {
            var result = await service.UpdateVehicleAsync(id, request, ct);
            if (!result.IsSuccess)
            {
                if (result.ValidationErrors.Count > 0)
                {
                    return Results.ValidationProblem(result.ValidationErrors.ToDictionary(e => "Error", _ => result.ValidationErrors.ToArray()));
                }

                return result.Error!.Contains("no encontrado", StringComparison.OrdinalIgnoreCase)
                    ? Results.NotFound(new { error = result.Error })
                    : Results.BadRequest(new { error = result.Error });
            }

            return Results.Ok(result.Value);
        })
        .WithName("UpdateVehicle")
        .WithSummary("Actualizar datos y capacidades de un vehículo");

        group.MapPatch("/vehicles/{id:guid}/status", async (Guid id, UpdateVehicleStatusRequest request, IFleetService service, CancellationToken ct) =>
        {
            var result = await service.UpdateVehicleStatusAsync(id, request.Status, ct);
            if (!result.IsSuccess)
            {
                return Results.NotFound(new { error = result.Error });
            }

            return Results.Ok(result.Value);
        })
        .WithName("UpdateVehicleStatus")
        .WithSummary("Actualizar estado de un vehículo");

        group.MapDelete("/vehicles/{id:guid}", async (Guid id, IFleetService service, CancellationToken ct) =>
        {
            var result = await service.DeleteVehicleAsync(id, ct);
            if (!result.IsSuccess)
            {
                return Results.NotFound(new { error = result.Error });
            }

            return Results.NoContent();
        })
        .WithName("DeleteVehicle")
        .WithSummary("Eliminar un vehículo de la flota");

        // --- Conductores ---
        group.MapPost("/drivers", async (CreateDriverRequest request, IFleetService service, CancellationToken ct) =>
        {
            var result = await service.RegisterDriverAsync(request, ct);
            if (!result.IsSuccess)
            {
                return result.ValidationErrors.Count > 0
                    ? Results.ValidationProblem(result.ValidationErrors.ToDictionary(e => "Error", _ => result.ValidationErrors.ToArray()))
                    : Results.BadRequest(new { error = result.Error });
            }

            return Results.Created($"/api/v1/fleet/drivers/{result.Value!.Id}", result.Value);
        })
        .WithName("RegisterDriver")
        .WithSummary("Registrar un nuevo conductor en el equipo");

        group.MapGet("/drivers", async (DriverStatus? status, IFleetService service, CancellationToken ct) =>
        {
            var result = await service.GetDriversAsync(status, ct);
            return Results.Ok(result.Value);
        })
        .WithName("GetDrivers")
        .WithSummary("Listar conductores del inquilino activo");

        group.MapPut("/drivers/{id:guid}", async (Guid id, UpdateDriverRequest request, IFleetService service, CancellationToken ct) =>
        {
            var result = await service.UpdateDriverAsync(id, request, ct);
            if (!result.IsSuccess)
            {
                if (result.ValidationErrors.Count > 0)
                {
                    return Results.ValidationProblem(result.ValidationErrors.ToDictionary(e => "Error", _ => result.ValidationErrors.ToArray()));
                }

                return Results.NotFound(new { error = result.Error });
            }

            return Results.Ok(result.Value);
        })
        .WithName("UpdateDriver")
        .WithSummary("Actualizar datos de un conductor");

        group.MapPatch("/drivers/{id:guid}/status", async (Guid id, UpdateDriverStatusRequest request, IFleetService service, CancellationToken ct) =>
        {
            var result = await service.UpdateDriverStatusAsync(id, request.Status, ct);
            if (!result.IsSuccess)
            {
                return Results.NotFound(new { error = result.Error });
            }

            return Results.Ok(result.Value);
        })
        .WithName("UpdateDriverStatus")
        .WithSummary("Actualizar estado de un conductor");

        group.MapDelete("/drivers/{id:guid}", async (Guid id, IFleetService service, CancellationToken ct) =>
        {
            var result = await service.DeleteDriverAsync(id, ct);
            if (!result.IsSuccess)
            {
                return Results.NotFound(new { error = result.Error });
            }

            return Results.NoContent();
        })
        .WithName("DeleteDriver")
        .WithSummary("Eliminar un conductor del equipo");

        return app;
    }
}
