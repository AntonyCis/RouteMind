using RouteMind.Application.Common.Models;

namespace RouteMind.Application.Common.Interfaces;

public interface IFileStorageService
{
    Task<Result<PresignedUploadUrlDto>> GeneratePresignedUploadUrlAsync(
        GenerateUploadUrlRequest request,
        CancellationToken ct = default);

    string GetFileUrl(string objectKey);
}
