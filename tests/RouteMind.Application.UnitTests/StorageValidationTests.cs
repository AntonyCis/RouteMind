using RouteMind.Application.Common.Models;
using RouteMind.Application.Common.Validators;
using Xunit;

namespace RouteMind.Application.UnitTests;

public class StorageValidationTests
{
    private readonly GenerateUploadUrlRequestValidator _validator = new();

    [Fact]
    public void ValidImage_ShouldPassValidation()
    {
        var request = new GenerateUploadUrlRequest("delivery_proof.jpg", "image/jpeg", "proofs");
        var result = _validator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("signature.png", "image/png")]
    [InlineData("document.pdf", "application/pdf")]
    [InlineData("photo.webp", "image/webp")]
    public void AllowedExtensionsAndContentTypes_ShouldPassValidation(string filename, string contentType)
    {
        var request = new GenerateUploadUrlRequest(filename, contentType, "proofs");
        var result = _validator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("script.exe", "application/octet-stream")]
    [InlineData("photo.php", "image/jpeg")]
    [InlineData("document.sh", "text/plain")]
    [InlineData("", "image/jpeg")]
    public void DisallowedExtensionsOrContentTypes_ShouldFailValidation(string filename, string contentType)
    {
        var request = new GenerateUploadUrlRequest(filename, contentType, "proofs");
        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("../malicious")]
    [InlineData("folder with spaces")]
    [InlineData("folder/subfolder")]
    public void InvalidFolderNames_ShouldFailValidation(string folder)
    {
        var request = new GenerateUploadUrlRequest("photo.jpg", "image/jpeg", folder);
        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
    }
}
