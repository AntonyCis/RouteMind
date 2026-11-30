using RouteMind.Application.Common.Interfaces;
using RouteMind.Application.Common.Models;

namespace RouteMind.Api.Endpoints;

public static class StorageEndpoints
{
    public static IEndpointRouteBuilder MapStorageEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/storage")
                       .WithTags("Storage & Delivery Proofs");

        group.MapPost("/upload-url", async (
            GenerateUploadUrlRequest request,
            IFileStorageService storageService,
            CancellationToken ct) =>
        {
            var result = await storageService.GeneratePresignedUploadUrlAsync(request, ct);
            if (!result.IsSuccess)
            {
                return result.ValidationErrors.Count > 0
                    ? Results.ValidationProblem(result.ValidationErrors.ToDictionary(e => "Error", _ => result.ValidationErrors.ToArray()))
                    : Results.BadRequest(new { error = result.Error });
            }

            return Results.Ok(result.Value);
        })
        .WithName("GenerateUploadUrl")
        .WithSummary("Generar URL prefirmada de AWS S3 para subir fotos de entrega y firmas directamente a la nube");

        return app;
    }
}
