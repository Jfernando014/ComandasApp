using ComandasApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ComandasApp.Infrastructure.Persistence.Configurations
{
    public class PaymentConfig : IEntityTypeConfiguration<Payment>
    {
        public void Configure(EntityTypeBuilder<Payment> builder)
        {
            builder.HasKey(p => p.Id);

            builder.Property(p => p.Id)
                .ValueGeneratedNever();

            builder.HasIndex(p => p.OrderId)
                .IsUnique();

            builder.Property(p => p.Amount)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            builder.Property(p => p.AmountReceived)
                .HasColumnType("decimal(18,2)");

            builder.Property(p => p.ChangeAmount)
                .HasColumnType("decimal(18,2)")
                .IsRequired()
                .HasDefaultValue(0m);

            builder.Property(p => p.Method)
                .HasConversion<string>()
                .IsRequired()
                .HasMaxLength(30);

            builder.Property(p => p.Reference)
                .HasMaxLength(100);

            builder.Property(p => p.PaidAt)
                .IsRequired();
        }
    }
}
