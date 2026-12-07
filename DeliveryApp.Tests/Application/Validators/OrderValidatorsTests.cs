using DeliveryApp.Application.DTOs.Orders;
using DeliveryApp.Application.Validators.Orders;
using DeliveryApp.Domain.Enums;
using FluentValidation.TestHelper;

namespace DeliveryApp.Tests.Application.Validators
{
    public class OrderValidatorsTests
    {
        private readonly CreateOrderDtoValidator _createOrderValidator = new();
        private readonly CreateOrderItemDtoValidator _createOrderItemValidator = new();
        private readonly UpdateOrderStatusDtoValidator _updateStatusValidator = new();

        private static CreateOrderDto CreateValidOrderDto() => new()
        {
            RestaurantId = Guid.NewGuid(),
            DeliveryAddress = "Delivery Street 42",
            Latitude = 50.45,
            Longitude = 30.52,
            OrderItems = new List<CreateOrderItemDto>
            {
                new() { MenuItemId = Guid.NewGuid(), Quantity = 2 }
            }
        };

        [Fact]
        public void CreateOrderDtoValidator_WhenValid_ShouldNotHaveErrors()
        {
            _createOrderValidator.TestValidate(CreateValidOrderDto()).ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void CreateOrderDtoValidator_WhenRestaurantIdIsEmpty_ShouldHaveError()
        {
            var dto = CreateValidOrderDto();
            dto.RestaurantId = Guid.Empty;

            _createOrderValidator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.RestaurantId);
        }

        [Theory]
        [InlineData("")]
        [InlineData("1234")]
        public void CreateOrderDtoValidator_WhenDeliveryAddressIsEmptyOrTooShort_ShouldHaveError(string address)
        {
            var dto = CreateValidOrderDto();
            dto.DeliveryAddress = address;

            _createOrderValidator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.DeliveryAddress);
        }

        [Fact]
        public void CreateOrderDtoValidator_WhenDeliveryAddressExceedsMaxLength_ShouldHaveError()
        {
            var dto = CreateValidOrderDto();
            dto.DeliveryAddress = new string('A', 201);

            _createOrderValidator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.DeliveryAddress);
        }

        [Theory]
        [InlineData(-91, 0)]
        [InlineData(91, 0)]
        [InlineData(0, -181)]
        [InlineData(0, 181)]
        public void CreateOrderDtoValidator_WhenCoordinatesOutOfBounds_ShouldHaveError(double lat, double lon)
        {
            var dto = CreateValidOrderDto();
            dto.Latitude = lat;
            dto.Longitude = lon;

            var result = _createOrderValidator.TestValidate(dto);

            Assert.False(result.IsValid);
        }

        [Fact]
        public void CreateOrderDtoValidator_WhenOrderItemsEmpty_ShouldHaveError()
        {
            var dto = CreateValidOrderDto();
            dto.OrderItems = new List<CreateOrderItemDto>();

            _createOrderValidator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.OrderItems);
        }

        [Fact]
        public void CreateOrderDtoValidator_WhenNestedOrderItemInvalid_ShouldHaveError()
        {
            var dto = CreateValidOrderDto();
            dto.OrderItems = new List<CreateOrderItemDto>
            {
                new() { MenuItemId = Guid.Empty, Quantity = 0 }
            };

            var result = _createOrderValidator.TestValidate(dto);

            result.ShouldHaveValidationErrorFor("OrderItems[0].MenuItemId");
            result.ShouldHaveValidationErrorFor("OrderItems[0].Quantity");
        }

        [Theory]
        [InlineData(1)]
        [InlineData(50)]
        public void CreateOrderItemDtoValidator_WhenQuantityWithinRange_ShouldNotHaveErrors(int quantity)
        {
            var dto = new CreateOrderItemDto { MenuItemId = Guid.NewGuid(), Quantity = quantity };

            _createOrderItemValidator.TestValidate(dto).ShouldNotHaveAnyValidationErrors();
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(51)]
        public void CreateOrderItemDtoValidator_WhenQuantityOutOfRange_ShouldHaveError(int quantity)
        {
            var dto = new CreateOrderItemDto { MenuItemId = Guid.NewGuid(), Quantity = quantity };

            _createOrderItemValidator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Quantity);
        }

        [Fact]
        public void UpdateOrderStatusDtoValidator_WhenValidEnum_ShouldNotHaveErrors()
        {
            var dto = new UpdateOrderStatusDto { Status = OrderStatus.Cooking };

            _updateStatusValidator.TestValidate(dto).ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void UpdateOrderStatusDtoValidator_WhenInvalidEnum_ShouldHaveError()
        {
            var dto = new UpdateOrderStatusDto { Status = (OrderStatus)999 };

            _updateStatusValidator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Status);
        }
    }
}
