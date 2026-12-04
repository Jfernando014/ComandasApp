using ComandasApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ComandasApp.Infrastructure.Persistence.Configurations
{
    public class MenuCategoryConfig : IEntityTypeConfiguration<MenuCategory>
    {
        public void Configure(EntityTypeBuilder<MenuCategory> builder)
        {
            builder.HasKey(c => c.Id);

            builder.Property(c => c.Name)
                .IsRequired()
                .HasMaxLength(100);

            builder.HasIndex(c => c.Name)
                .IsUnique();

            builder.Property(c => c.Icon)
                .IsRequired()
                .HasMaxLength(50)
                .HasDefaultValue("restaurant");

            builder.Property(c => c.DisplayOrder)
                .IsRequired()
                .HasDefaultValue(0);

            builder.Property(c => c.IsRequired)
                .IsRequired()
                .HasDefaultValue(true);

            builder.Property(c => c.AllowsMultiple)
                .IsRequired()
                .HasDefaultValue(false);

            builder.Property(c => c.UsesDailyBasePrice)
                .IsRequired()
                .HasDefaultValue(false);

            builder.Property(c => c.IsActive)
                .IsRequired()
                .HasDefaultValue(true);
        }
    }
}
