using ComandasApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ComandasApp.Infrastructure.Persistence.Configurations
{
    public class OrderConfig : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> builder)
        {
            builder.HasKey(o => o.Id);

            builder.Property(o => o.OrderNumber)
                .IsRequired()
                .HasDefaultValue(0);

            builder.Property(o => o.TableNumber)
                .IsRequired()
                .HasMaxLength(20);

            builder.Property(o => o.CustomerName)
                .HasMaxLength(100);

            builder.Property(o => o.GuestCount)
                .IsRequired()
                .HasDefaultValue(1);

            builder.Property(o => o.Notes)
                .HasMaxLength(500);

            builder.Property(o => o.Status)
                .HasConversion<string>() // Guarda el Enum como texto en la BD
                .IsRequired()
                .HasMaxLength(30);

            builder.Ignore(o => o.IsPaid);

            builder.HasOne(o => o.Table)
                .WithMany()
                .HasForeignKey(o => o.TableId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasOne(o => o.Payment)
                .WithOne()
                .HasForeignKey<Payment>(p => p.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            // Relación con OrderItem
            builder.HasMany(o => o.Items)
                .WithOne()
                .HasForeignKey(i => i.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Metadata.FindNavigation(nameof(Order.Items))!
                   .SetPropertyAccessMode(PropertyAccessMode.Field);
        }
    }
}
