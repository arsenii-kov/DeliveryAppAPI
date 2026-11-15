using DeliveryApp.Application.DTOs.Orders;
using FluentValidation;

namespace DeliveryApp.Application.Validators.Orders
{
    public class CreateOrderItemDtoValidator : AbstractValidator<CreateOrderItemDto>
    {
        public CreateOrderItemDtoValidator()
        {
            RuleFor(x => x.MenuItemId)
                .NotEmpty().WithMessage("MenuItemId is required.");

            RuleFor(x => x.Quantity)
                .GreaterThan(0).WithMessage("Quantity must be greater than zero.")
                .LessThanOrEqualTo(50).WithMessage("Quantity cannot exceed 50 items per position.");
        }
    }
}