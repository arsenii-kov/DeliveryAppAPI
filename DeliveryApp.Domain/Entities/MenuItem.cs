namespace DeliveryApp.Domain.Entities
{
    public class MenuItem
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid RestaurantId { get; set; }
        public Restaurant Restaurant { get; set; } = null!;
        public string Name { get; set; } = string.Empty;
        public string Decription { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string Category {  get; set; } = string.Empty;
        public bool IsAvailable { get; set; } = true;

    }
}
