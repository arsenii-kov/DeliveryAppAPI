using DeliveryApp.Application.Interfaces.ServiceInterfaces;
using DeliveryApp.Application.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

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

            services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());    

            return services;
        }
    }
}
