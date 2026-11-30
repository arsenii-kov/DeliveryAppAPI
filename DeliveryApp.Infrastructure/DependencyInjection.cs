using DeliveryApp.Application.Interfaces;
using DeliveryApp.Infrastructure.Authentication;
using DeliveryApp.Infrastructure.Caching;
using DeliveryApp.Infrastructure.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DeliveryApp.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

            services.AddScoped<IOrderRepository, OrderRepository>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IRestaurantRepository, RestaurantRepository>();
            services.AddScoped<ICourierRepository, CourierRepository>();
            services.AddScoped<IMenuItemRepository, MenuItemRepository>();

            services.AddScoped<IUnitOfWork, UnitOfWork>();

            services.AddSingleton<IPasswordHasher, PasswordHasher>();

            services.Configure<JwtOptions>(configuration.GetSection("JwtSettings"));
            services.AddScoped<IJwtProvider, JwtProvider>();


            // 1. Подключаем провайдер IDistributedCache поверх Redis (Memurai)
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = configuration.GetConnectionString("Redis");
                options.InstanceName = "DeliveryApp_";
            });

            services.AddScoped<ICacheService, RedisCacheService>();

            return services;
        }
    }
}
