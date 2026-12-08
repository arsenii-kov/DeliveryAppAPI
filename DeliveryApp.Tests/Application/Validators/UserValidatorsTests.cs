using DeliveryApp.Application.DTOs.Users;
using DeliveryApp.Application.Validators.Users;
using DeliveryApp.Domain.Enums;
using FluentValidation.TestHelper;

namespace DeliveryApp.Tests.Application.Validators
{
    public class UserValidatorsTests
    {
        private readonly RegisterUserDtoValidator _registerValidator = new();
        private readonly RegisterCourierDtoValidator _registerCourierValidator = new();
        private readonly LoginDtoValidator _loginValidator = new();

        private static RegisterUserDto CreateValidRegisterDto() => new()
        {
            Name = "John Doe",
            Email = "john.doe@example.com",
            Password = "Password123",
            PhoneNumber = "+380501234567"
        };

        [Fact]
        public void RegisterUserDtoValidator_WhenValid_ShouldNotHaveErrors()
        {
            var result = _registerValidator.TestValidate(CreateValidRegisterDto());

            result.ShouldNotHaveAnyValidationErrors();
        }

        [Theory]
        [InlineData("")]
        [InlineData("A")]
        public void RegisterUserDtoValidator_WhenNameIsEmptyOrTooShort_ShouldHaveError(string name)
        {
            var dto = CreateValidRegisterDto();
            dto.Name = name;

            var result = _registerValidator.TestValidate(dto);

            result.ShouldHaveValidationErrorFor(x => x.Name);
        }

        [Fact]
        public void RegisterUserDtoValidator_WhenNameExceedsMaxLength_ShouldHaveError()
        {
            var dto = CreateValidRegisterDto();
            dto.Name = new string('a', 101);

            var result = _registerValidator.TestValidate(dto);

            result.ShouldHaveValidationErrorFor(x => x.Name);
        }

        [Theory]
        [InlineData("")]
        [InlineData("not-an-email")]
        public void RegisterUserDtoValidator_WhenEmailIsInvalid_ShouldHaveError(string email)
        {
            var dto = CreateValidRegisterDto();
            dto.Email = email;

            var result = _registerValidator.TestValidate(dto);

            result.ShouldHaveValidationErrorFor(x => x.Email);
        }

        [Fact]
        public void RegisterUserDtoValidator_WhenEmailExceedsMaxLength_ShouldHaveError()
        {
            var dto = CreateValidRegisterDto();
            dto.Email = $"{new string('a', 140)}@example.com";

            var result = _registerValidator.TestValidate(dto);

            result.ShouldHaveValidationErrorFor(x => x.Email);
        }

        [Theory]
        [InlineData("")]
        [InlineData("12345")]
        public void RegisterUserDtoValidator_WhenPasswordIsEmptyOrTooShort_ShouldHaveError(string password)
        {
            var dto = CreateValidRegisterDto();
            dto.Password = password;

            var result = _registerValidator.TestValidate(dto);

            result.ShouldHaveValidationErrorFor(x => x.Password);
        }

        [Fact]
        public void RegisterUserDtoValidator_WhenPasswordExceedsMaxLength_ShouldHaveError()
        {
            var dto = CreateValidRegisterDto();
            dto.Password = new string('p', 101);

            var result = _registerValidator.TestValidate(dto);

            result.ShouldHaveValidationErrorFor(x => x.Password);
        }

        [Theory]
        [InlineData("")]
        [InlineData("0123456789")]
        [InlineData("1234567")]
        [InlineData("+1234567890123456")]
        [InlineData("abc1234567")]
        public void RegisterUserDtoValidator_WhenPhoneNumberIsInvalid_ShouldHaveError(string phone)
        {
            var dto = CreateValidRegisterDto();
            dto.PhoneNumber = phone;

            var result = _registerValidator.TestValidate(dto);

            result.ShouldHaveValidationErrorFor(x => x.PhoneNumber);
        }

        [Fact]
        public void LoginDtoValidator_WhenValid_ShouldNotHaveErrors()
        {
            var dto = new LoginDto { Email = "user@example.com", Password = "secret" };

            var result = _loginValidator.TestValidate(dto);

            result.ShouldNotHaveAnyValidationErrors();
        }

        [Theory]
        [InlineData("")]
        [InlineData("invalid-email")]
        public void LoginDtoValidator_WhenEmailIsInvalid_ShouldHaveError(string email)
        {
            var dto = new LoginDto { Email = email, Password = "secret" };

            var result = _loginValidator.TestValidate(dto);

            result.ShouldHaveValidationErrorFor(x => x.Email);
        }

        [Fact]
        public void LoginDtoValidator_WhenPasswordIsEmpty_ShouldHaveError()
        {
            var dto = new LoginDto { Email = "user@example.com", Password = "" };

            var result = _loginValidator.TestValidate(dto);

            result.ShouldHaveValidationErrorFor(x => x.Password);
        }

        [Fact]
        public void RegisterCourierDtoValidator_WhenValid_ShouldNotHaveErrors()
        {
            var dto = new RegisterCourierDto
            {
                Name = "Alex Courier",
                Email = "alex@example.com",
                Password = "Password123",
                PhoneNumber = "+380501234567",
                VehicleType = VehicleType.Car
            };

            _registerCourierValidator.TestValidate(dto).ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void RegisterCourierDtoValidator_WhenVehicleTypeIsInvalid_ShouldHaveError()
        {
            var dto = new RegisterCourierDto
            {
                Name = "Alex Courier",
                Email = "alex@example.com",
                Password = "Password123",
                PhoneNumber = "+380501234567",
                VehicleType = (VehicleType)999
            };

            _registerCourierValidator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.VehicleType);
        }
    }
}
