using System.Text.RegularExpressions;
using Amazon;
using Amazon.S3;
using Amazon.S3.Model;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using RouteMind.Application.Common.Interfaces;
using RouteMind.Application.Common.Models;

namespace RouteMind.Infrastructure.Services;

public class AwsS3StorageService : IFileStorageService
{
    private readonly IAmazonS3? _s3Client;
    private readonly ICurrentTenantService _tenantService;
    private readonly IValidator<GenerateUploadUrlRequest> _validator;
    private readonly string _bucketName;
    private readonly string _region;
    private readonly string? _cloudFrontDomain;

    public AwsS3StorageService(
        IConfiguration configuration,
        ICurrentTenantService tenantService,
        IValidator<GenerateUploadUrlRequest> validator)
    {
        _tenantService = tenantService;
        _validator = validator;

        _bucketName = configuration["AWS:BucketName"] ?? "routemind-proofs-dev";
        _region = configuration["AWS:Region"] ?? "us-east-1";
        _cloudFrontDomain = configuration["AWS:CloudFrontDomain"];

        try
        {
            var regionEndpoint = RegionEndpoint.GetBySystemName(_region);
            _s3Client = new AmazonS3Client(regionEndpoint);
        }
        catch
        {
            // En desarrollo local sin credenciales de AWS, se permite continuar en modo simulado/local
            _s3Client = null;
        }
    }

    public async Task<Result<PresignedUploadUrlDto>> GeneratePresignedUploadUrlAsync(
        GenerateUploadUrlRequest request,
        CancellationToken ct = default)
    {
        var validation = await _validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result<PresignedUploadUrlDto>.ValidationFailure(validation.Errors.Select(e => e.ErrorMessage));
        }

        var tenantId = _tenantService.TenantId;
        if (!tenantId.HasValue)
        {
            return Result<PresignedUploadUrlDto>.Failure("Inquilino no identificado. Proporcione el header 'X-Tenant-Id'.");
        }

        var safeFileName = SanitizeFileName(request.FileName);
        var now = DateTime.UtcNow;
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var objectKey = $"tenants/{tenantId.Value}/{request.Folder.ToLowerInvariant()}/{now:yyyy}/{now:MM}/{uniqueId}_{safeFileName}";
        var expiresAt = now.AddMinutes(15);

        string uploadUrl;

        if (_s3Client != null)
        {
            try
            {
                var s3Request = new GetPreSignedUrlRequest
                {
                    BucketName = _bucketName,
                    Key = objectKey,
                    Verb = HttpVerb.PUT,
                    Expires = expiresAt,
                    ContentType = request.ContentType
                };

                uploadUrl = await _s3Client.GetPreSignedURLAsync(s3Request);
            }
            catch
            {
                // Fallback si no hay credenciales AWS activas en local
                uploadUrl = $"https://{_bucketName}.s3.{_region}.amazonaws.com/{objectKey}?mock-presigned=true&expires={expiresAt:yyyyMMddHHmmss}";
            }
        }
        else
        {
            uploadUrl = $"https://{_bucketName}.s3.{_region}.amazonaws.com/{objectKey}?mock-presigned=true&expires={expiresAt:yyyyMMddHHmmss}";
        }

        var fileUrl = GetFileUrl(objectKey);

        return Result<PresignedUploadUrlDto>.Success(new PresignedUploadUrlDto(
            UploadUrl: uploadUrl,
            ObjectKey: objectKey,
            FileUrl: fileUrl,
            ExpiresAtUtc: expiresAt
        ));
    }

    public string GetFileUrl(string objectKey)
    {
        if (!string.IsNullOrEmpty(_cloudFrontDomain))
        {
            return $"https://{_cloudFrontDomain.TrimEnd('/')}/{objectKey}";
        }

        return $"https://{_bucketName}.s3.{_region}.amazonaws.com/{objectKey}";
    }

    private static string SanitizeFileName(string fileName)
    {
        var nameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        var cleanName = Regex.Replace(nameWithoutExt, @"[^a-zA-Z0-9_-]", "-");
        return $"{cleanName}{ext}";
    }
}
