using DeliveryApp.Domain.Entities;
using DeliveryApp.Domain.Enums;

namespace DeliveryApp.Tests.Domain
{
    public class CourierTests
    {
        private static Courier CreateCourier()
        {
            return new Courier
            {
                UserId = Guid.NewGuid(),
                VehicleType = VehicleType.Car
            };
        }

        [Fact]
        public void AddDeliveryReward_WhenFeeIsPositive_ShouldIncrementCompletedOrdersAndAddToEarnings()
        {
            var courier = CreateCourier();

            courier.AddDeliveryReward(12.50m);

            Assert.Equal(1, courier.CompletedOrders);
            Assert.Equal(12.50m, courier.TotalEarnings);
        }

        [Fact]
        public void AddDeliveryReward_WhenFeeIsZero_ShouldIncrementCompletedOrdersAndKeepEarnings()
        {
            var courier = CreateCourier();

            courier.AddDeliveryReward(0m);

            Assert.Equal(1, courier.CompletedOrders);
            Assert.Equal(0m, courier.TotalEarnings);
        }

        [Fact]
        public void AddDeliveryReward_WhenCalledMultipleTimes_ShouldAccumulateOrdersAndEarnings()
        {
            var courier = CreateCourier();

            courier.AddDeliveryReward(5.00m);
            courier.AddDeliveryReward(7.25m);
            courier.AddDeliveryReward(10.75m);

            Assert.Equal(3, courier.CompletedOrders);
            Assert.Equal(23.00m, courier.TotalEarnings);
        }

        [Theory]
        [InlineData(-0.01)]
        [InlineData(-10.0)]
        public void AddDeliveryReward_WhenFeeIsNegative_ShouldThrowArgumentExceptionAndNotChangeStats(decimal negativeFee)
        {
            var courier = CreateCourier();
            courier.CompletedOrders = 2;
            courier.TotalEarnings = 15.00m;

            Assert.Throws<ArgumentException>(() => courier.AddDeliveryReward(negativeFee));
            Assert.Equal(2, courier.CompletedOrders);
            Assert.Equal(15.00m, courier.TotalEarnings);
        }
    }
}
