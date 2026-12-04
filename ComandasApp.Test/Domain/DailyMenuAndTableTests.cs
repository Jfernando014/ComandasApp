using ComandasApp.Domain.Common.Exceptions;
using ComandasApp.Domain.Entities;

namespace ComandasApp.Test.Domain
{
    public class DailyMenuAndTableTests
    {
        [Fact]
        public void Table_Create_DefaultsCodeAndValidatesConstraints()
        {
            var table = Table.Create(5, capacity: 4);

            Assert.Equal(5, table.Number);
            Assert.Equal("M5", table.Code);
            Assert.Equal(4, table.Capacity);
            Assert.True(table.IsActive);

            Assert.Throws<DomainException>(() => Table.Create(0));
            Assert.Throws<DomainException>(() => Table.Create(1, capacity: 0));
        }

        [Fact]
        public void DailyMenu_ReplaceItemsAndToggleAvailability_WorksCorrectly()
        {
            var date = new DateOnly(2026, 12, 3);
            var menu = DailyMenu.Create(date, 15000m, "Menú del Día", "Incluye sobremesa");

            var p1 = Guid.NewGuid();
            var p2 = Guid.NewGuid();
            var p3 = Guid.NewGuid();

            menu.ReplaceItems([p1, p2, p1]);
            Assert.Equal(2, menu.Items.Count);

            var afterToggle = menu.ToggleItemAvailability(p1);
            Assert.False(afterToggle);

            // Reemplazar quita p2, mantiene p1 (vuelve a disponible) y agrega p3
            menu.ReplaceItems([p1, p3]);
            Assert.Equal(2, menu.Items.Count);
            Assert.Contains(menu.Items, i => i.ProductId == p1 && i.IsAvailable);
            Assert.Contains(menu.Items, i => i.ProductId == p3 && i.IsAvailable);
            Assert.DoesNotContain(menu.Items, i => i.ProductId == p2);
        }

        [Fact]
        public void DailyMenu_NegativeBasePrice_ThrowsDomainException()
        {
            Assert.Throws<DomainException>(() => DailyMenu.Create(new DateOnly(2026, 12, 3), -100m));
        }

        [Fact]
        public void Product_CreateWithCategoryAndIcon_SetsProperties()
        {
            var category = MenuCategory.Create("Proteína", "set_meal", 3, true, false, usesDailyBasePrice: true);
            var product = Product.Create("Carne de Res", "Asada", 0m, category.Id, "kebab_dining");

            Assert.Equal(category.Id, product.CategoryId);
            Assert.Equal("kebab_dining", product.Icon);
            Assert.True(product.IsAvailable);

            product.SetAvailability(false);
            Assert.False(product.IsAvailable);
        }
    }
}
