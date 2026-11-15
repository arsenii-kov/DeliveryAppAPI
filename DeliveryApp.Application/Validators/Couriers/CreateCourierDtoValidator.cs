using DeliveryApp.Application.DTOs.Couriers;
using FluentValidation;

namespace DeliveryApp.Application.Validators.Couriers
{
    public class CreateCourierDtoValidator : AbstractValidator<CreateCourierDto>
    {
        public CreateCourierDtoValidator()
        {
            RuleFor(x => x.UserId)
                .NotEmpty().WithMessage("UserId is required.");

            RuleFor(x => x.VehicleType)
                .IsInEnum().WithMessage("Invalid vehicle type.");
        }
    }
}