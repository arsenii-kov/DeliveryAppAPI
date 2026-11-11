using DeliveryApp.Application.Interfaces;
using DeliveryApp.Infrastructure.Authentication;
using DeliveryApp.Infrastructure.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace DeliveryApp.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services)
        {
            services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

            services.AddScoped<IOrderRepository, OrderRepository>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IRestaurantRepository, RestaurantRepository>();
            services.AddScoped<ICourierRepository, CourierRepository>();
            services.AddScoped<IMenuItemRepository, MenuItemRepository>();

            services.AddScoped<IUnitOfWork, UnitOfWork>();

            services.AddSingleton<IPasswordHasher, PasswordHasher>();

            return services;
        }
    }
}
