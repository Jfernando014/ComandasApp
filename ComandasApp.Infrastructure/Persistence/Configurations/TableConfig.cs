using ComandasApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ComandasApp.Infrastructure.Persistence.Configurations
{
    public class TableConfig : IEntityTypeConfiguration<Table>
    {
        public void Configure(EntityTypeBuilder<Table> builder)
        {
            builder.HasKey(t => t.Id);

            builder.Property(t => t.Number)
                .IsRequired();

            builder.HasIndex(t => t.Number)
                .IsUnique();

            builder.Property(t => t.Code)
                .IsRequired()
                .HasMaxLength(20);

            builder.HasIndex(t => t.Code)
                .IsUnique();

            builder.Property(t => t.Capacity)
                .IsRequired()
                .HasDefaultValue(4);

            builder.Property(t => t.IsActive)
                .IsRequired()
                .HasDefaultValue(true);
        }
    }
}
