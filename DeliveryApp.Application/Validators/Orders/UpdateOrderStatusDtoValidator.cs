using DeliveryApp.Application.DTOs.Orders;
using FluentValidation;

namespace DeliveryApp.Application.Validators.Orders
{
    public class UpdateOrderStatusDtoValidator : AbstractValidator<UpdateOrderStatusDto>
    {
        public UpdateOrderStatusDtoValidator()
        {
            RuleFor(x => x.Status)
                .IsInEnum().WithMessage("Invalid order status.");

            RuleFor(x => x.UserRole)
                .IsInEnum().WithMessage("Invalid user role.");
        }
    }
}