using FluentValidation;
using RouteMind.Application.Modules.Routing.DTOs;

namespace RouteMind.Application.Modules.Routing.Validators;

public class OptimizeRouteRequestValidator : AbstractValidator<OptimizeRouteRequest>
{
    public OptimizeRouteRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre de la ruta es obligatorio.")
            .MaximumLength(150).WithMessage("El nombre no puede exceder 150 caracteres.");

        RuleFor(x => x.VehicleId)
            .NotEmpty().WithMessage("Debe asignar un vehículo válido.");

        RuleFor(x => x.DriverId)
            .NotEmpty().WithMessage("Debe asignar un conductor válido.");

        RuleFor(x => x.DepotCoordinates)
            .NotNull().WithMessage("Las coordenadas del almacén/depósito de salida son obligatorias.");

        When(x => x.DepotCoordinates != null, () =>
        {
            RuleFor(x => x.DepotCoordinates.Latitude)
                .InclusiveBetween(-90.0, 90.0).WithMessage("La latitud del depósito debe estar entre -90 y 90.");

            RuleFor(x => x.DepotCoordinates.Longitude)
                .InclusiveBetween(-180.0, 180.0).WithMessage("La longitud del depósito debe estar entre -180 y 180.");
        });

        RuleFor(x => x.OrderIds)
            .NotEmpty().WithMessage("Debe incluir al menos un pedido para optimizar la ruta.");
    }
}
