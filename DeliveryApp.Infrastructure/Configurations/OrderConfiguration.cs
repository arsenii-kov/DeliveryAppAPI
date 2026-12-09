using DeliveryApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DeliveryApp.Infrastructure.Configurations
{
    public class OrderConfiguration : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> builder)
        {
            builder.HasKey(o => o.Id);

            builder.Property(o => o.ClientId)
                .IsRequired();
            builder.Property(o => o.RestaurantId)
                .IsRequired();
            builder.Property(o => o.CourierId)
                .IsRequired(false);
            builder.Property(o => o.Status)
                .IsRequired();
            builder.Property(o => o.TotalAmount)
                .IsRequired()
                .HasPrecision(18, 2);
            builder.Property(o => o.DeliveryFee)
                .IsRequired()
                .HasPrecision(18, 2);
            builder.Property(o => o.DeliveryAddress)
                .IsRequired()
                .HasMaxLength(200);
            builder.Property(o => o.CreatedAt)
                .IsRequired();
            builder.Property(o => o.DeliveredAt)
                .IsRequired(false);
            builder.Property(o => o.Latitude)
                .IsRequired();
            builder.Property(o => o.Longitude)
                .IsRequired();
            builder.Property(o => o.Version)
                .IsRowVersion();

            builder.HasOne(o => o.Client)
                .WithMany()
                .HasForeignKey(o => o.ClientId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(o => o.Restaurant)
                .WithMany(r => r.Orders)
                .HasForeignKey(o => o.RestaurantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(o => o.Courier)
                .WithMany()
                .HasForeignKey(o => o.CourierId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
