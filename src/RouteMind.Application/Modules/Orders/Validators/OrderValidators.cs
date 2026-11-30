using FluentValidation;
using RouteMind.Application.Modules.Orders.DTOs;

namespace RouteMind.Application.Modules.Orders.Validators;

public class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequest>
{
    public CreateOrderRequestValidator()
    {
        RuleFor(x => x.OrderCode)
            .NotEmpty().WithMessage("El código del pedido es obligatorio.")
            .MaximumLength(50).WithMessage("El código del pedido no puede exceder 50 caracteres.");

        RuleFor(x => x.CustomerName)
            .NotEmpty().WithMessage("El nombre del cliente es obligatorio.")
            .MaximumLength(150).WithMessage("El nombre del cliente no puede exceder 150 caracteres.");

        RuleFor(x => x.CustomerPhone)
            .MaximumLength(30).WithMessage("El teléfono no puede exceder 30 caracteres.");

        RuleFor(x => x.DeliveryAddress)
            .NotEmpty().WithMessage("La dirección de entrega es obligatoria.")
            .MaximumLength(300).WithMessage("La dirección no puede exceder 300 caracteres.");

        RuleFor(x => x.Latitude)
            .InclusiveBetween(-90.0, 90.0).WithMessage("La latitud debe estar entre -90 y 90.");

        RuleFor(x => x.Longitude)
            .InclusiveBetween(-180.0, 180.0).WithMessage("La longitud debe estar entre -180 y 180.");

        RuleFor(x => x.WeightKg)
            .GreaterThanOrEqualTo(0).WithMessage("El peso no puede ser negativo.");

        RuleFor(x => x.VolumeM3)
            .GreaterThanOrEqualTo(0).WithMessage("El volumen no puede ser negativo.");

        RuleFor(x => x)
            .Must(x => !x.PreferredDeliveryTimeStartUtc.HasValue ||
                       !x.PreferredDeliveryTimeEndUtc.HasValue ||
                       x.PreferredDeliveryTimeEndUtc >= x.PreferredDeliveryTimeStartUtc)
            .WithMessage("La ventana horaria de entrega es inválida (la hora de fin debe ser posterior a la de inicio).");
    }
}
