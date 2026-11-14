using Microsoft.EntityFrameworkCore;
using DeliveryApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DeliveryApp.Infrastructure.Configurations
{
    public class CourierConfiguration : IEntityTypeConfiguration<Courier>
    {
        public void Configure(EntityTypeBuilder<Courier> builder)
        {
            builder.HasKey(c => c.Id);

            builder.Property(c => c.UserId)
                .IsRequired();
            builder.Property(c => c.VehicleType)
                .IsRequired();
            builder.Property(c => c.IsActive)
                .IsRequired()
                .HasDefaultValue(false);
            builder.Property( c => c.TotalEarnings)
                .HasPrecision(18, 2);

            builder.HasOne(c => c.User)
                .WithOne()
                .HasForeignKey<Courier>(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
