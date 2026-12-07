using DeliveryApp.Application.DTOs.Couriers;
using DeliveryApp.Application.Validators.Couriers;
using DeliveryApp.Domain.Enums;
using FluentValidation.TestHelper;

namespace DeliveryApp.Tests.Application.Validators
{
    public class CourierValidatorsTests
    {
        private readonly CreateCourierDtoValidator _createCourierValidator = new();
        private readonly UpdateCourierLocationDtoValidator _updateLocationValidator = new();

        [Fact]
        public void CreateCourierDtoValidator_WhenValid_ShouldNotHaveErrors()
        {
            var dto = new CreateCourierDto
            {
                UserId = Guid.NewGuid(),
                VehicleType = VehicleType.Car
            };

            _createCourierValidator.TestValidate(dto).ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void CreateCourierDtoValidator_WhenUserIdIsEmpty_ShouldHaveError()
        {
            var dto = new CreateCourierDto
            {
                UserId = Guid.Empty,
                VehicleType = VehicleType.Bycycle
            };

            _createCourierValidator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.UserId);
        }

        [Fact]
        public void CreateCourierDtoValidator_WhenVehicleTypeIsInvalidEnum_ShouldHaveError()
        {
            var dto = new CreateCourierDto
            {
                UserId = Guid.NewGuid(),
                VehicleType = (VehicleType)999
            };

            _createCourierValidator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.VehicleType);
        }

        [Theory]
        [InlineData(-90, -180)]
        [InlineData(0, 0)]
        [InlineData(90, 180)]
        public void UpdateCourierLocationDtoValidator_WhenCoordinatesWithinBounds_ShouldNotHaveErrors(double lat, double lon)
        {
            var dto = new UpdateCourierLocationDto { Latitude = lat, Longitude = lon };

            _updateLocationValidator.TestValidate(dto).ShouldNotHaveAnyValidationErrors();
        }

        [Theory]
        [InlineData(-90.1)]
        [InlineData(90.1)]
        public void UpdateCourierLocationDtoValidator_WhenLatitudeOutOfBounds_ShouldHaveError(double lat)
        {
            var dto = new UpdateCourierLocationDto { Latitude = lat, Longitude = 0 };

            _updateLocationValidator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Latitude);
        }

        [Theory]
        [InlineData(-180.1)]
        [InlineData(180.1)]
        public void UpdateCourierLocationDtoValidator_WhenLongitudeOutOfBounds_ShouldHaveError(double lon)
        {
            var dto = new UpdateCourierLocationDto { Latitude = 0, Longitude = lon };

            _updateLocationValidator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Longitude);
        }
    }
}
