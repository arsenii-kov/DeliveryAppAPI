
namespace DeliveryApp.Domain.Enums
{
    public enum OrderStatus
    {
        Created = 1,
        Confirmed = 2,
        Cooking = 3,
        ReadyForPickup = 4,
        inDelivery = 5,
        Delivered = 6,
        Cancelled = 7,
    }
}
