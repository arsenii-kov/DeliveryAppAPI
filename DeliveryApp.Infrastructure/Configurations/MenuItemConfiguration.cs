using DeliveryApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DeliveryApp.Infrastructure.Configurations
{
    public class MenuItemConfiguration : IEntityTypeConfiguration<MenuItem>
    {
        public void Configure(EntityTypeBuilder<MenuItem> builder)
        {
            builder.HasKey(m => m.Id);

            builder.Property(m => m.RestaurantId)
                .IsRequired();
            builder.Property(m => m.Name)
                .IsRequired()
                .HasMaxLength(100);
            builder.Property(m => m.Description)
                .HasMaxLength(500);
            builder.Property(m => m.Price)
                .IsRequired()
                .HasPrecision(18, 2);
            builder.Property(m => m.Category)
                .IsRequired()
                .HasMaxLength(50);
            builder.Property(m => m.IsAvailable)
                .IsRequired()
                .HasDefaultValue(true);
        }
    }
}
