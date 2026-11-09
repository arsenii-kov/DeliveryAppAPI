namespace DeliveryApp.Application.DTOs.Restaurants
{
    public class RestaurantDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public bool IsActive { get; set; }
        public List<MenuItemDto>? MenuItems { get; set; }
    }
}
