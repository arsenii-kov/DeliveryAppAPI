namespace DeliveryApp.Application.Interfaces
{
    public interface IUnitOfWork
    {
        IOrderRepository Orders { get; }
        IUserRepository Users { get; }
        IRestaurantRepository Restaurants { get; }
        ICourierRepository Couriers { get; }
        IMenuItemRepository MenuItems { get; }

        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
