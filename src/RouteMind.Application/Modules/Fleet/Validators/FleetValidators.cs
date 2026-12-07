using FluentValidation;
using RouteMind.Application.Modules.Fleet.DTOs;

namespace RouteMind.Application.Modules.Fleet.Validators;

public class CreateVehicleRequestValidator : AbstractValidator<CreateVehicleRequest>
{
    public CreateVehicleRequestValidator()
    {
        RuleFor(x => x.PlateNumber)
            .NotEmpty().WithMessage("La placa del vehículo es obligatoria.")
            .MaximumLength(20).WithMessage("La placa no puede exceder 20 caracteres.");

        RuleFor(x => x.Model)
            .MaximumLength(100).WithMessage("El modelo no puede exceder 100 caracteres.");

        RuleFor(x => x.MaxWeightKg)
            .GreaterThan(0).WithMessage("La capacidad de peso debe ser mayor a 0 kg.");

        RuleFor(x => x.MaxVolumeM3)
            .GreaterThan(0).WithMessage("La capacidad de volumen debe ser mayor a 0 m3.");
    }
}

public class UpdateVehicleRequestValidator : AbstractValidator<UpdateVehicleRequest>
{
    public UpdateVehicleRequestValidator()
    {
        RuleFor(x => x.PlateNumber)
            .NotEmpty().WithMessage("La placa del vehículo es obligatoria.")
            .MaximumLength(20).WithMessage("La placa no puede exceder 20 caracteres.");

        RuleFor(x => x.Model)
            .MaximumLength(100).WithMessage("El modelo no puede exceder 100 caracteres.");

        RuleFor(x => x.MaxWeightKg)
            .GreaterThan(0).WithMessage("La capacidad de peso debe ser mayor a 0 kg.");

        RuleFor(x => x.MaxVolumeM3)
            .GreaterThan(0).WithMessage("La capacidad de volumen debe ser mayor a 0 m3.");
    }
}

public class CreateDriverRequestValidator : AbstractValidator<CreateDriverRequest>
{
    public CreateDriverRequestValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("El nombre del conductor es obligatorio.")
            .MaximumLength(100).WithMessage("El nombre no puede exceder 100 caracteres.");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("El apellido del conductor es obligatorio.")
            .MaximumLength(100).WithMessage("El apellido no puede exceder 100 caracteres.");

        RuleFor(x => x.Phone)
            .NotEmpty().WithMessage("El teléfono de contacto es obligatorio.")
            .MaximumLength(30).WithMessage("El teléfono no puede exceder 30 caracteres.");

        RuleFor(x => x.LicenseNumber)
            .NotEmpty().WithMessage("El número de licencia es obligatorio.")
            .MaximumLength(50).WithMessage("La licencia no puede exceder 50 caracteres.");
    }
}

public class UpdateDriverRequestValidator : AbstractValidator<UpdateDriverRequest>
{
    public UpdateDriverRequestValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("El nombre del conductor es obligatorio.")
            .MaximumLength(100).WithMessage("El nombre no puede exceder 100 caracteres.");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("El apellido del conductor es obligatorio.")
            .MaximumLength(100).WithMessage("El apellido no puede exceder 100 caracteres.");

        RuleFor(x => x.Phone)
            .NotEmpty().WithMessage("El teléfono de contacto es obligatorio.")
            .MaximumLength(30).WithMessage("El teléfono no puede exceder 30 caracteres.");

        RuleFor(x => x.LicenseNumber)
            .NotEmpty().WithMessage("El número de licencia es obligatorio.")
            .MaximumLength(50).WithMessage("La licencia no puede exceder 50 caracteres.");
    }
}
