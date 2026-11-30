namespace DeliveryApp.Application.DTOs.Couriers
{
    public class CourierLocationCacheDto
    {
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
