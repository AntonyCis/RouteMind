namespace RouteMind.Application.Common.Models;

public record GenerateUploadUrlRequest(
    string FileName,
    string ContentType,
    string Folder = "proofs"
);

public record PresignedUploadUrlDto(
    string UploadUrl,
    string ObjectKey,
    string FileUrl,
    DateTime ExpiresAtUtc
);
