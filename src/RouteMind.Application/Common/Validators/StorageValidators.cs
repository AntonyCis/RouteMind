using FluentValidation;
using RouteMind.Application.Common.Models;

namespace RouteMind.Application.Common.Validators;

public class GenerateUploadUrlRequestValidator : AbstractValidator<GenerateUploadUrlRequest>
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".pdf"
    };

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp", "application/pdf"
    };

    public GenerateUploadUrlRequestValidator()
    {
        RuleFor(x => x.FileName)
            .NotEmpty().WithMessage("El nombre de archivo es obligatorio.")
            .MaximumLength(200).WithMessage("El nombre de archivo no puede exceder 200 caracteres.")
            .Must(HaveAllowedExtension).WithMessage("Extensión de archivo no permitida. Formatos válidos: .jpg, .jpeg, .png, .webp, .pdf");

        RuleFor(x => x.ContentType)
            .NotEmpty().WithMessage("El Content-Type es obligatorio.")
            .Must(ct => AllowedContentTypes.Contains(ct.Trim())).WithMessage("Content-Type no permitido.");

        RuleFor(x => x.Folder)
            .NotEmpty().WithMessage("La carpeta de destino es obligatoria.")
            .Matches("^[a-zA-Z0-9_-]+$").WithMessage("Nombre de carpeta inválido.");
    }

    private static bool HaveAllowedExtension(string fileName)
    {
        var ext = Path.GetExtension(fileName);
        return !string.IsNullOrEmpty(ext) && AllowedExtensions.Contains(ext);
    }
}
