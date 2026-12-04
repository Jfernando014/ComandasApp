using ComandasApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ComandasApp.Infrastructure.Persistence.Configurations
{
    public class DailyMenuConfig : IEntityTypeConfiguration<DailyMenu>
    {
        public void Configure(EntityTypeBuilder<DailyMenu> builder)
        {
            builder.HasKey(m => m.Id);

            builder.Property(m => m.Date)
                .IsRequired();

            builder.HasIndex(m => m.Date)
                .IsUnique();

            builder.Property(m => m.Title)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(m => m.BasePrice)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            builder.Property(m => m.Notes)
                .HasMaxLength(500);

            builder.Property(m => m.SourceText)
                .HasMaxLength(4000);

            builder.Property(m => m.IsPublished)
                .IsRequired()
                .HasDefaultValue(true);

            builder.Property(m => m.UpdatedAt)
                .IsRequired();

            builder.HasMany(m => m.Items)
                .WithOne()
                .HasForeignKey(i => i.DailyMenuId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Metadata.FindNavigation(nameof(DailyMenu.Items))!
                .SetPropertyAccessMode(PropertyAccessMode.Field);
        }
    }
}
