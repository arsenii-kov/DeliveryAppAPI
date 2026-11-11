using DeliveryApp.Application.Interfaces.ServiceInterfaces;
using DeliveryApp.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DeliveryApp.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddScoped<IOrderService, OrderService>();
            services.AddScoped<IRestaurantService, RestaurantService>();
            services.AddScoped<ICourierService, CourierService>();
            services.AddScoped<IUserService, UserService>();

            return services;
        }
    }
}
