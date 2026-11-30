using FluentValidation;
using RouteMind.Application.Modules.Auth.DTOs;

namespace RouteMind.Application.Modules.Auth.Validators;

public class RegisterTenantRequestValidator : AbstractValidator<RegisterTenantRequest>
{
    public RegisterTenantRequestValidator()
    {
        RuleFor(x => x.CompanyName)
            .NotEmpty().WithMessage("La razón social o nombre de la empresa es obligatorio.")
            .MaximumLength(150).WithMessage("El nombre de la empresa no puede superar los 150 caracteres.");

        RuleFor(x => x.TaxId)
            .NotEmpty().WithMessage("El RUC / Identificación Fiscal es obligatorio.")
            .Length(8, 20).WithMessage("El RUC / Identificación Fiscal debe tener entre 8 y 20 caracteres.")
            .Matches("^[a-zA-Z0-9]+$").WithMessage("El RUC debe contener solo caracteres alfanuméricos.");

        RuleFor(x => x.ContactEmail)
            .NotEmpty().WithMessage("El correo electrónico corporativo es obligatorio.")
            .EmailAddress().WithMessage("El formato del correo electrónico no es válido.")
            .MaximumLength(200).WithMessage("El correo no puede exceder 200 caracteres.");

        RuleFor(x => x.AdminFullName)
            .NotEmpty().WithMessage("El nombre del administrador es obligatorio.")
            .MaximumLength(150).WithMessage("El nombre del administrador no puede exceder 150 caracteres.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("La contraseña es obligatoria.")
            .MinimumLength(8).WithMessage("La contraseña debe tener al menos 8 caracteres.");
    }
}

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("El correo electrónico es obligatorio.")
            .EmailAddress().WithMessage("El formato del correo electrónico no es válido.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("La contraseña es obligatoria.");
    }
}
