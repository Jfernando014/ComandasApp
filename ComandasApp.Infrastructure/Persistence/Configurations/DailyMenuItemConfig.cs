using ComandasApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ComandasApp.Infrastructure.Persistence.Configurations
{
    public class DailyMenuItemConfig : IEntityTypeConfiguration<DailyMenuItem>
    {
        public void Configure(EntityTypeBuilder<DailyMenuItem> builder)
        {
            builder.HasKey(i => i.Id);

            builder.Property(i => i.Id)
                .ValueGeneratedNever();

            builder.Property(i => i.IsAvailable)
                .IsRequired()
                .HasDefaultValue(true);

            builder.HasIndex(i => new { i.DailyMenuId, i.ProductId })
                .IsUnique();

            builder.HasOne(i => i.Product)
                .WithMany()
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
