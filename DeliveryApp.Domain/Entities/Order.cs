using DeliveryApp.Domain.Enums;

namespace DeliveryApp.Domain.Entities
{
    public class Order
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid ClientId { get; set; }
        public User Client { get; set; } = null!;

        public Guid RestaurantId { get; set; }
        public Restaurant Restaurant { get; set; } = null!;

        public Guid? CourierId { get; set; }
        public Courier? Courier { get; set; } = null!;

        public OrderStatus Status { get; set; } = OrderStatus.Created;
        public decimal TotalAmount { get; set; }
        public decimal DeliveryFee { get; set; }
        public string DeliveryAddress { get; set; } = string.Empty;
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? DeliveredAt { get; set; }
        public uint Version {  get; set; }
        

        public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();


        public void ChangeStatus(OrderStatus newStatus, UserRole role)
        {
            bool isValidTransition = (Status, newStatus, role) switch
            {
                (OrderStatus.Created, OrderStatus.Cancelled, UserRole.Client) => true,

                (OrderStatus.Created, OrderStatus.Confirmed, UserRole.Restaurant) => true,
                (OrderStatus.Created, OrderStatus.Cancelled, UserRole.Restaurant) => true,
                (OrderStatus.Confirmed, OrderStatus.Cooking, UserRole.Restaurant) => true,
                (OrderStatus.Confirmed, OrderStatus.Cancelled, UserRole.Restaurant) => true,
                (OrderStatus.Cooking, OrderStatus.ReadyForPickup, UserRole.Restaurant) => true,

                (OrderStatus.ReadyForPickup, OrderStatus.inDelivery, UserRole.Courier) => true,
                (OrderStatus.inDelivery, OrderStatus.Delivered, UserRole.Courier) => true,

                // Админу можно всё, остальное запрещено
                (_, _, UserRole.Admin) => true,
                _ => false
            };

            if (!isValidTransition)
            {
                throw new InvalidOperationException($"Role {role} cannot change order status from {Status} to {newStatus}.");
            }

            Status = newStatus;

            if (newStatus == OrderStatus.Delivered)
            {
                DeliveredAt = DateTime.UtcNow;
            }
        }

        public void AssignCourier(Guid courierId)
        {
            if (CourierId != null)
            {
                throw new InvalidOperationException("The order has already been assigned to another courier");
            }

            if (Status != OrderStatus.Confirmed && Status != OrderStatus.Cooking && Status != OrderStatus.ReadyForPickup)
            {
                throw new InvalidOperationException("A courier can not take an order with this status.");
            }

            CourierId = courierId;
        }

        public void CompleteDelivery(Guid courierId)
        {
            if (courierId != CourierId)
            {
                throw new InvalidOperationException("Only the assigned courier can complete this order.");
            }

            ChangeStatus(OrderStatus.Delivered, UserRole.Courier);
        }

        public void CalculateDeliveryFee(double restaurantLat, double restaurantLon)
        {
            const double earthRadiusKm = 6371.0;
            const double roadDetourFactor = 1.3;
            const decimal baseFee = 5.00m;
            const decimal ratePerKm = 2.50m;

            double dLat = ToRadians(Latitude - restaurantLat);
            double dLon = ToRadians(Longitude - restaurantLon);

            double lat1Rad = ToRadians(restaurantLat);
            double lat2Rad = ToRadians(Latitude);

            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                       Math.Cos(lat1Rad) * Math.Cos(lat2Rad) *
                       Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

            double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            double straightDistanceKm = earthRadiusKm * c;
            double roadDistanceKm = straightDistanceKm * roadDetourFactor;

            decimal calculatedFee = baseFee + ((decimal)roadDistanceKm * ratePerKm);
            DeliveryFee = Math.Round(calculatedFee, 2);
            TotalAmount += DeliveryFee;
        }

        private static double ToRadians(double degrees)
        {
            return degrees * Math.PI / 180.0;
        }
    }
}
