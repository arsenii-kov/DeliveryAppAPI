using DeliveryApp.Application.DTOs.Couriers;
using FluentValidation;

namespace DeliveryApp.Application.Validators.Couriers
{
    public class UpdateCourierLocationDtoValidator : AbstractValidator<UpdateCourierLocationDto>
    {
        public UpdateCourierLocationDtoValidator()
        {
            RuleFor(x => x.Latitude)
                .InclusiveBetween(-90, 90).WithMessage("Latitude must be between -90 and 90.");

            RuleFor(x => x.Longitude)
                .InclusiveBetween(-180, 180).WithMessage("Longitude must be between -180 and 180.");
        }
    }
}