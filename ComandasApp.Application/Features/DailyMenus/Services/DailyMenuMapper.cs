using ComandasApp.Contracts.Menu;
using ComandasApp.Domain.Entities;

namespace ComandasApp.Application.Features.DailyMenus.Services
{
    public static class DailyMenuMapper
    {
        public static DailyMenuDto ToDto(DailyMenu menu, IEnumerable<MenuCategory> categories)
        {
            var orderedCategories = categories
                .Where(c => c.IsActive)
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.Name)
                .ToList();

            var categoryLookup = orderedCategories.ToDictionary(c => c.Id);

            var sections = new List<DailyMenuSectionDto>();

            foreach (var category in orderedCategories)
            {
                var categoryItems = menu.Items
                    .Where(i => i.Product != null && i.Product.CategoryId == category.Id)
                    .OrderBy(i => i.Product.Name)
                    .Select(i => MapItem(i, category, menu.BasePrice))
                    .ToList();

                sections.Add(new DailyMenuSectionDto
                {
                    CategoryId = category.Id,
                    CategoryName = category.Name,
                    CategoryIcon = category.Icon,
                    DisplayOrder = category.DisplayOrder,
                    IsRequired = category.IsRequired,
                    AllowsMultiple = category.AllowsMultiple,
                    UsesDailyBasePrice = category.UsesDailyBasePrice,
                    Items = categoryItems
                });
            }

            // Incluir ítems sin categoría asignada (si existieran) en una sección genérica
            var uncategorizedItems = menu.Items
                .Where(i => i.Product != null && (!i.Product.CategoryId.HasValue || !categoryLookup.ContainsKey(i.Product.CategoryId.Value)))
                .OrderBy(i => i.Product.Name)
                .Select(i => new DailyMenuItemDto
                {
                    Id = i.Id,
                    ProductId = i.ProductId,
                    ProductName = i.Product.Name,
                    Description = i.Product.Description,
                    Icon = i.Product.Icon,
                    CategoryId = i.Product.CategoryId,
                    CategoryName = "Otros",
                    CategoryIcon = "restaurant_menu",
                    ExtraPrice = i.Product.Price,
                    EffectivePrice = i.Product.Price,
                    IsAvailable = i.IsAvailable
                })
                .ToList();

            if (uncategorizedItems.Count > 0)
            {
                sections.Add(new DailyMenuSectionDto
                {
                    CategoryId = Guid.Empty,
                    CategoryName = "Otros",
                    CategoryIcon = "restaurant_menu",
                    DisplayOrder = 999,
                    IsRequired = false,
                    AllowsMultiple = true,
                    UsesDailyBasePrice = false,
                    Items = uncategorizedItems
                });
            }

            return new DailyMenuDto
            {
                Id = menu.Id,
                Date = menu.Date,
                Title = menu.Title,
                BasePrice = menu.BasePrice,
                Notes = menu.Notes,
                SourceText = menu.SourceText,
                IsPublished = menu.IsPublished,
                UpdatedAt = menu.UpdatedAt,
                Sections = sections
            };
        }

        private static DailyMenuItemDto MapItem(DailyMenuItem item, MenuCategory category, decimal basePrice)
        {
            var effectivePrice = category.UsesDailyBasePrice
                ? basePrice + item.Product.Price
                : item.Product.Price;

            return new DailyMenuItemDto
            {
                Id = item.Id,
                ProductId = item.ProductId,
                ProductName = item.Product.Name,
                Description = item.Product.Description,
                Icon = item.Product.Icon,
                CategoryId = category.Id,
                CategoryName = category.Name,
                CategoryIcon = category.Icon,
                ExtraPrice = item.Product.Price,
                EffectivePrice = effectivePrice,
                IsAvailable = item.IsAvailable
            };
        }
    }
}
