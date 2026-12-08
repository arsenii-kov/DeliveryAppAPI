using DeliveryApp.Application.Interfaces;
using DeliveryApp.Domain.Entities;
using DeliveryApp.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DeliveryApp.Infrastructure.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(ApplicationDbContext context, IPasswordHasher passwordHasher)
        {
            // 1. Admin
            if (!await context.Users.AnyAsync(u => u.Email == "admin@delivery.com"))
            {
                context.Users.Add(new User
                {
                    Name = "System Admin",
                    Email = "admin@delivery.com",
                    PasswordHash = passwordHasher.HashPassword("Admin123!"),
                    PhoneNumber = "+380500000001",
                    Role = UserRole.Admin,
                    CreatedAt = DateTime.UtcNow
                });
            }

            // 2. Demo Client
            if (!await context.Users.AnyAsync(u => u.Email == "client@delivery.com"))
            {
                context.Users.Add(new User
                {
                    Name = "Demo Client",
                    Email = "client@delivery.com",
                    PasswordHash = passwordHasher.HashPassword("Client123!"),
                    PhoneNumber = "+380500000002",
                    Role = UserRole.Client,
                    CreatedAt = DateTime.UtcNow
                });
            }

            // 3. Restaurants, MenuItems, and Restaurant Managers
            if (!await context.Restaurants.AnyAsync())
            {
                var pizzaRestaurant = new Restaurant
                {
                    Name = "Pizza Napoli",
                    Address = "Khreshchatyk St 22, Kyiv",
                    Latitude = 50.4501,
                    Longitude = 30.5234,
                    IsActive = true,
                    MenuItems = new List<MenuItem>
                    {
                        new()
                        {
                            Name = "Margherita",
                            Description = "Classic tomato sauce, mozzarella, and fresh basil",
                            Price = 11.50m,
                            Category = "Pizza",
                            IsAvailable = true
                        },
                        new()
                        {
                            Name = "Pepperoni",
                            Description = "Spicy pepperoni salami with mozzarella",
                            Price = 13.90m,
                            Category = "Pizza",
                            IsAvailable = true
                        },
                        new()
                        {
                            Name = "Quattro Formaggi",
                            Description = "Mozzarella, gorgonzola, parmesan, and fontina",
                            Price = 14.50m,
                            Category = "Pizza",
                            IsAvailable = true
                        },
                        new()
                        {
                            Name = "Cola 0.5L",
                            Description = "Chilled sparkling drink",
                            Price = 2.50m,
                            Category = "Drinks",
                            IsAvailable = true
                        }
                    }
                };

                var sushiRestaurant = new Restaurant
                {
                    Name = "Sushi Master",
                    Address = "Velyka Vasylkivska St 15, Kyiv",
                    Latitude = 50.4398,
                    Longitude = 30.5167,
                    IsActive = true,
                    MenuItems = new List<MenuItem>
                    {
                        new()
                        {
                            Name = "Philadelphia Roll",
                            Description = "Fresh salmon, cream cheese, cucumber, avocado",
                            Price = 15.00m,
                            Category = "Sushi",
                            IsAvailable = true
                        },
                        new()
                        {
                            Name = "California Roll",
                            Description = "Crab mix, avocado, cucumber, tobiko",
                            Price = 12.80m,
                            Category = "Sushi",
                            IsAvailable = true
                        },
                        new()
                        {
                            Name = "Miso Soup",
                            Description = "Traditional miso broth with tofu and wakame",
                            Price = 5.50m,
                            Category = "Soups",
                            IsAvailable = true
                        },
                        new()
                        {
                            Name = "Chicken Ramen",
                            Description = "Rich broth, noodles, marinated egg, and chicken",
                            Price = 11.00m,
                            Category = "Soups",
                            IsAvailable = true
                        }
                    }
                };

                context.Restaurants.AddRange(pizzaRestaurant, sushiRestaurant);

                if (!await context.Users.AnyAsync(u => u.Email == "pizza@delivery.com"))
                {
                    context.Users.Add(new User
                    {
                        Name = "Pizza Napoli Manager",
                        Email = "pizza@delivery.com",
                        PasswordHash = passwordHasher.HashPassword("Rest123!"),
                        PhoneNumber = "+380500000010",
                        Role = UserRole.Restaurant,
                        RestaurantId = pizzaRestaurant.Id,
                        CreatedAt = DateTime.UtcNow
                    });
                }

                if (!await context.Users.AnyAsync(u => u.Email == "sushi@delivery.com"))
                {
                    context.Users.Add(new User
                    {
                        Name = "Sushi Master Manager",
                        Email = "sushi@delivery.com",
                        PasswordHash = passwordHasher.HashPassword("Rest123!"),
                        PhoneNumber = "+380500000011",
                        Role = UserRole.Restaurant,
                        RestaurantId = sushiRestaurant.Id,
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            // 4. Couriers
            if (!await context.Users.AnyAsync(u => u.Email == "courier1@delivery.com"))
            {
                var courierUser1 = new User
                {
                    Name = "Alex Courier",
                    Email = "courier1@delivery.com",
                    PasswordHash = passwordHasher.HashPassword("Courier123!"),
                    PhoneNumber = "+380500000020",
                    Role = UserRole.Courier,
                    CreatedAt = DateTime.UtcNow
                };

                context.Users.Add(courierUser1);
                context.Couriers.Add(new Courier
                {
                    UserId = courierUser1.Id,
                    VehicleType = VehicleType.Car,
                    IsActive = true,
                    CurrentLatitude = 50.4480,
                    CurrentLongitude = 30.5200
                });
            }

            if (!await context.Users.AnyAsync(u => u.Email == "courier2@delivery.com"))
            {
                var courierUser2 = new User
                {
                    Name = "Max Courier",
                    Email = "courier2@delivery.com",
                    PasswordHash = passwordHasher.HashPassword("Courier123!"),
                    PhoneNumber = "+380500000021",
                    Role = UserRole.Courier,
                    CreatedAt = DateTime.UtcNow
                };

                context.Users.Add(courierUser2);
                context.Couriers.Add(new Courier
                {
                    UserId = courierUser2.Id,
                    VehicleType = VehicleType.Scooter,
                    IsActive = false,
                    CurrentLatitude = 50.4420,
                    CurrentLongitude = 30.5180
                });
            }

            await context.SaveChangesAsync();
        }
    }
}
