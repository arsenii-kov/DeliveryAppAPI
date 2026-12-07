using DeliveryApp.Application.DTOs.Restaurants;
using DeliveryApp.Application.Validators.Restaurants;
using FluentValidation.TestHelper;

namespace DeliveryApp.Tests.Application.Validators
{
    public class RestaurantValidatorsTests
    {
        private readonly CreateRestaurantDtoValidator _createRestaurantValidator = new();
        private readonly CreateMenuItemDtoValidator _createMenuItemValidator = new();
        private readonly UpdateMenuItemDtoValidator _updateMenuItemValidator = new();

        private static CreateRestaurantDto CreateValidRestaurantDto() => new()
        {
            Name = "Good Food",
            Address = "Main Street 12",
            Latitude = 50.45,
            Longitude = 30.52
        };

        private static CreateMenuItemDto CreateValidMenuItemDto() => new()
        {
            Name = "Margherita",
            Description = "Tomato and mozzarella",
            Price = 12.50m,
            Category = "Pizza"
        };

        private static UpdateMenuItemDto CreateValidUpdateMenuItemDto() => new()
        {
            Name = "Pepperoni",
            Description = "Spicy salami",
            Price = 14.00m
        };

        [Fact]
        public void CreateRestaurantDtoValidator_WhenValid_ShouldNotHaveErrors()
        {
            var result = _createRestaurantValidator.TestValidate(CreateValidRestaurantDto());

            result.ShouldNotHaveAnyValidationErrors();
        }

        [Theory]
        [InlineData("")]
        [InlineData("A")]
        public void CreateRestaurantDtoValidator_WhenNameIsEmptyOrTooShort_ShouldHaveError(string name)
        {
            var dto = CreateValidRestaurantDto();
            dto.Name = name;

            _createRestaurantValidator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Name);
        }

        [Fact]
        public void CreateRestaurantDtoValidator_WhenNameExceedsMaxLength_ShouldHaveError()
        {
            var dto = CreateValidRestaurantDto();
            dto.Name = new string('R', 101);

            _createRestaurantValidator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Name);
        }

        [Theory]
        [InlineData("")]
        [InlineData("1234")]
        public void CreateRestaurantDtoValidator_WhenAddressIsEmptyOrTooShort_ShouldHaveError(string address)
        {
            var dto = CreateValidRestaurantDto();
            dto.Address = address;

            _createRestaurantValidator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Address);
        }

        [Fact]
        public void CreateRestaurantDtoValidator_WhenAddressExceedsMaxLength_ShouldHaveError()
        {
            var dto = CreateValidRestaurantDto();
            dto.Address = new string('A', 201);

            _createRestaurantValidator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Address);
        }

        [Theory]
        [InlineData(-90.01)]
        [InlineData(90.01)]
        public void CreateRestaurantDtoValidator_WhenLatitudeOutOfRange_ShouldHaveError(double latitude)
        {
            var dto = CreateValidRestaurantDto();
            dto.Latitude = latitude;

            _createRestaurantValidator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Latitude);
        }

        [Theory]
        [InlineData(-180.01)]
        [InlineData(180.01)]
        public void CreateRestaurantDtoValidator_WhenLongitudeOutOfRange_ShouldHaveError(double longitude)
        {
            var dto = CreateValidRestaurantDto();
            dto.Longitude = longitude;

            _createRestaurantValidator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Longitude);
        }

        [Fact]
        public void CreateMenuItemDtoValidator_WhenValid_ShouldNotHaveErrors()
        {
            _createMenuItemValidator.TestValidate(CreateValidMenuItemDto()).ShouldNotHaveAnyValidationErrors();
        }

        [Theory]
        [InlineData("")]
        [InlineData("X")]
        public void CreateMenuItemDtoValidator_WhenNameIsInvalid_ShouldHaveError(string name)
        {
            var dto = CreateValidMenuItemDto();
            dto.Name = name;

            _createMenuItemValidator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Name);
        }

        [Fact]
        public void CreateMenuItemDtoValidator_WhenNameOrDescriptionExceedsMaxLength_ShouldHaveErrors()
        {
            var dto = CreateValidMenuItemDto();
            dto.Name = new string('N', 51);
            dto.Description = new string('D', 251);

            var result = _createMenuItemValidator.TestValidate(dto);

            result.ShouldHaveValidationErrorFor(x => x.Name);
            result.ShouldHaveValidationErrorFor(x => x.Description);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5.5)]
        public void CreateMenuItemDtoValidator_WhenPriceIsNotPositive_ShouldHaveError(decimal price)
        {
            var dto = CreateValidMenuItemDto();
            dto.Price = price;

            _createMenuItemValidator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Price);
        }

        [Fact]
        public void CreateMenuItemDtoValidator_WhenCategoryIsEmptyOrTooLong_ShouldHaveError()
        {
            var emptyCategoryDto = CreateValidMenuItemDto();
            emptyCategoryDto.Category = "";

            var longCategoryDto = CreateValidMenuItemDto();
            longCategoryDto.Category = new string('C', 51);

            _createMenuItemValidator.TestValidate(emptyCategoryDto).ShouldHaveValidationErrorFor(x => x.Category);
            _createMenuItemValidator.TestValidate(longCategoryDto).ShouldHaveValidationErrorFor(x => x.Category);
        }

        [Fact]
        public void UpdateMenuItemDtoValidator_WhenValid_ShouldNotHaveErrors()
        {
            _updateMenuItemValidator.TestValidate(CreateValidUpdateMenuItemDto()).ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void UpdateMenuItemDtoValidator_WhenFieldsAreInvalid_ShouldHaveErrors()
        {
            var dto = new UpdateMenuItemDto
            {
                Name = "A",
                Description = new string('D', 251),
                Price = 0m
            };

            var result = _updateMenuItemValidator.TestValidate(dto);

            result.ShouldHaveValidationErrorFor(x => x.Name);
            result.ShouldHaveValidationErrorFor(x => x.Description);
            result.ShouldHaveValidationErrorFor(x => x.Price);
        }
    }
}
