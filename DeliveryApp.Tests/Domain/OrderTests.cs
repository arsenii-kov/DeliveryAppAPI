using DeliveryApp.Domain.Entities;
using DeliveryApp.Domain.Enums;

namespace DeliveryApp.Tests.Domain
{
    public class OrderTests
    {
        private static Order CreateOrderWithStatus(OrderStatus status)
        {
            return new Order
            {
                ClientId = Guid.NewGuid(),
                RestaurantId = Guid.NewGuid(),
                Status = status,
                DeliveryAddress = "Test Street 1",
                DeliveryFee = 5.0m,
                TotalAmount = 50.0m,
                CreatedAt = DateTime.UtcNow
            };
        }

        [Theory]
        [InlineData(OrderStatus.Confirmed)]
        [InlineData(OrderStatus.Cooking)]
        [InlineData(OrderStatus.ReadyForPickup)]
        public void AssignCourier_WhenStatusIsValidAndUnassigned_ShouldSetCourierId(OrderStatus validStatus)
        {
            var order = CreateOrderWithStatus(validStatus);
            var courierId = Guid.NewGuid();

            order.AssignCourier(courierId);

            Assert.Equal(courierId, order.CourierId);
        }

        [Fact]
        public void AssignCourier_WhenAlreadyAssigned_ShouldThrowInvalidOperationException()
        {
            var order = CreateOrderWithStatus(OrderStatus.Confirmed);
            var firstCourierId = Guid.NewGuid();
            var secondCourierId = Guid.NewGuid();

            order.AssignCourier(firstCourierId);

            Assert.Throws<InvalidOperationException>(() => order.AssignCourier(secondCourierId));
        }

        [Theory]
        [InlineData(OrderStatus.Created)]
        [InlineData(OrderStatus.inDelivery)]
        [InlineData(OrderStatus.Delivered)]
        [InlineData(OrderStatus.Cancelled)]
        public void AssignCourier_WhenStatusIsInvalid_ShouldThrowInvalidOperationException(OrderStatus invalidStatus)
        {
            var order = CreateOrderWithStatus(invalidStatus);
            var courierId = Guid.NewGuid();

            Assert.Throws<InvalidOperationException>(() => order.AssignCourier(courierId));
        }

        [Theory]
        [InlineData(OrderStatus.Created, OrderStatus.Cancelled, UserRole.Client)]
        [InlineData(OrderStatus.Created, OrderStatus.Confirmed, UserRole.Restaurant)]
        [InlineData(OrderStatus.Created, OrderStatus.Cancelled, UserRole.Restaurant)]
        [InlineData(OrderStatus.Confirmed, OrderStatus.Cooking, UserRole.Restaurant)]
        [InlineData(OrderStatus.Confirmed, OrderStatus.Cancelled, UserRole.Restaurant)]
        [InlineData(OrderStatus.Cooking, OrderStatus.ReadyForPickup, UserRole.Restaurant)]
        [InlineData(OrderStatus.ReadyForPickup, OrderStatus.inDelivery, UserRole.Courier)]
        [InlineData(OrderStatus.inDelivery, OrderStatus.Delivered, UserRole.Courier)]
        [InlineData(OrderStatus.Created, OrderStatus.Delivered, UserRole.Admin)]
        [InlineData(OrderStatus.Delivered, OrderStatus.Cancelled, UserRole.Admin)]
        [InlineData(OrderStatus.Cancelled, OrderStatus.Created, UserRole.Admin)]
        public void ChangeStatus_WhenTransitionIsValid_ShouldUpdateStatus(
            OrderStatus initialStatus,
            OrderStatus newStatus,
            UserRole role)
        {
            var order = CreateOrderWithStatus(initialStatus);

            order.ChangeStatus(newStatus, role);

            Assert.Equal(newStatus, order.Status);
            if (newStatus == OrderStatus.Delivered)
            {
                Assert.NotNull(order.DeliveredAt);
                Assert.True((DateTime.UtcNow - order.DeliveredAt.Value).TotalSeconds < 5);
            }
            else
            {
                Assert.Null(order.DeliveredAt);
            }
        }

        [Theory]
        [InlineData(OrderStatus.Created, OrderStatus.Confirmed, UserRole.Client)]
        [InlineData(OrderStatus.Confirmed, OrderStatus.Cancelled, UserRole.Client)]
        [InlineData(OrderStatus.inDelivery, OrderStatus.Cancelled, UserRole.Client)]
        [InlineData(OrderStatus.Created, OrderStatus.Cooking, UserRole.Restaurant)]
        [InlineData(OrderStatus.Cooking, OrderStatus.Cancelled, UserRole.Restaurant)]
        [InlineData(OrderStatus.ReadyForPickup, OrderStatus.inDelivery, UserRole.Restaurant)]
        [InlineData(OrderStatus.Confirmed, OrderStatus.inDelivery, UserRole.Courier)]
        [InlineData(OrderStatus.ReadyForPickup, OrderStatus.Delivered, UserRole.Courier)]
        [InlineData(OrderStatus.inDelivery, OrderStatus.Cancelled, UserRole.Courier)]
        public void ChangeStatus_WhenTransitionIsInvalid_ShouldThrowInvalidOperationExceptionAndKeepStatus(
            OrderStatus initialStatus,
            OrderStatus newStatus,
            UserRole role)
        {
            var order = CreateOrderWithStatus(initialStatus);

            Assert.Throws<InvalidOperationException>(() => order.ChangeStatus(newStatus, role));
            Assert.Equal(initialStatus, order.Status);
            Assert.Null(order.DeliveredAt);
        }

        [Fact]
        public void CompleteDelivery_WhenAssignedCourierAndInDelivery_ShouldMarkDeliveredAndSetDeliveredAt()
        {
            var courierId = Guid.NewGuid();
            var order = CreateOrderWithStatus(OrderStatus.inDelivery);
            order.CourierId = courierId;

            order.CompleteDelivery(courierId);

            Assert.Equal(OrderStatus.Delivered, order.Status);
            Assert.NotNull(order.DeliveredAt);
        }

        [Fact]
        public void CompleteDelivery_WhenDifferentCourier_ShouldThrowInvalidOperationException()
        {
            var order = CreateOrderWithStatus(OrderStatus.inDelivery);
            order.CourierId = Guid.NewGuid();

            Assert.Throws<InvalidOperationException>(() => order.CompleteDelivery(Guid.NewGuid()));
            Assert.Equal(OrderStatus.inDelivery, order.Status);
        }

        [Fact]
        public void CompleteDelivery_WhenNoCourierAssigned_ShouldThrowInvalidOperationException()
        {
            var order = CreateOrderWithStatus(OrderStatus.inDelivery);

            Assert.Throws<InvalidOperationException>(() => order.CompleteDelivery(Guid.NewGuid()));
            Assert.Equal(OrderStatus.inDelivery, order.Status);
        }

        [Theory]
        [InlineData(OrderStatus.Created)]
        [InlineData(OrderStatus.Confirmed)]
        [InlineData(OrderStatus.Cooking)]
        [InlineData(OrderStatus.ReadyForPickup)]
        [InlineData(OrderStatus.Delivered)]
        [InlineData(OrderStatus.Cancelled)]
        public void CompleteDelivery_WhenStatusIsNotInDelivery_ShouldThrowInvalidOperationException(OrderStatus status)
        {
            var courierId = Guid.NewGuid();
            var order = CreateOrderWithStatus(status);
            order.CourierId = courierId;

            Assert.Throws<InvalidOperationException>(() => order.CompleteDelivery(courierId));
            Assert.Equal(status, order.Status);
        }

        [Fact]
        public void CalculateDeliveryFee_WhenCoordinatesMatch_ShouldApplyBaseFeeAndUpdateTotalAmount()
        {
            var order = new Order
            {
                Latitude = 50.4501,
                Longitude = 30.5234,
                TotalAmount = 100.00m
            };

            order.CalculateDeliveryFee(50.4501, 30.5234);

            Assert.Equal(5.00m, order.DeliveryFee);
            Assert.Equal(105.00m, order.TotalAmount);
        }

        [Theory]
        [InlineData(50.0, 30.0, 50.01, 30.0, 100.00, 8.61, 108.61)]
        [InlineData(0.0, 0.0, 0.0, 1.0, 20.00, 366.38, 386.38)]
        public void CalculateDeliveryFee_WhenCoordinatesDiffer_ShouldCalculateHaversineFeeAndAddToTotalAmount(
            double restaurantLat,
            double restaurantLon,
            double deliveryLat,
            double deliveryLon,
            decimal initialTotal,
            decimal expectedFee,
            decimal expectedTotal)
        {
            var order = new Order
            {
                Latitude = deliveryLat,
                Longitude = deliveryLon,
                TotalAmount = initialTotal
            };

            order.CalculateDeliveryFee(restaurantLat, restaurantLon);

            Assert.Equal(expectedFee, order.DeliveryFee);
            Assert.Equal(expectedTotal, order.TotalAmount);
        }
    }
}
