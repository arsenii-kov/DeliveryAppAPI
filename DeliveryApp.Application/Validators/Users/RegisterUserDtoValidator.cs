using DeliveryApp.Application.DTOs.Users;
using DeliveryApp.Domain.Enums;
using FluentValidation;

namespace DeliveryApp.Application.Validators.Users
{
    public class RegisterUserDtoValidator : AbstractValidator<RegisterUserDto>
    {
        public RegisterUserDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Name is required.")
                .MinimumLength(2).WithMessage("Name must be at least 2 characters long.")
                .MaximumLength(100).WithMessage("Name must not exceed 100 characters.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email is required.")
                .EmailAddress().WithMessage("Invalid email format.")
                .MaximumLength(150).WithMessage("Email must not exceed 150 characters.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Password is required.")
                .MinimumLength(6).WithMessage("Password must be at least 6 characters long.")
                .MaximumLength(100).WithMessage("Password must not exceed 100 characters.");

            RuleFor(x => x.PhoneNumber)
                .NotEmpty().WithMessage("Phone number is required.")
                .Matches(@"^\+?[1-9]\d{7,14}$").WithMessage("Invalid phone number format.");

            RuleFor(x => x.Role)
                .IsInEnum().WithMessage("Invalid user role.");

            RuleFor(x => x.RestaurantId)
                .NotEmpty().WithMessage("RestaurantId is required for restaurant role.")
                .When(x => x.Role == UserRole.Restaurant);
        }
    }
}