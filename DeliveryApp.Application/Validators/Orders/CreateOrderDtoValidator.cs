using DeliveryApp.Application.DTOs.Orders;
using FluentValidation;

namespace DeliveryApp.Application.Validators.Orders
{
    public class CreateOrderDtoValidator : AbstractValidator<CreateOrderDto>
    {
        public CreateOrderDtoValidator()
        {
            RuleFor(x => x.Latitude)
            .InclusiveBetween(-90, 90).WithMessage("Latitude must be between -90 and 90.");
            RuleFor(x => x.Longitude)
            .InclusiveBetween(-180, 180).WithMessage("Latitude must be between -180 and 180.");
        }
    }
}
