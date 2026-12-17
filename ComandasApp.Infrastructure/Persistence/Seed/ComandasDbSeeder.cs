using ComandasApp.Application.Common;
using ComandasApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ComandasApp.Infrastructure.Persistence.Seed
{
    public static class ComandasDbSeeder
    {
        public static async Task SeedAsync(ComandasDbContext context, CancellationToken cancellationToken = default)
        {
            // 1. Categorías base del Menú del Día
            if (!await context.MenuCategories.AnyAsync(cancellationToken))
            {
                var categories = new[]
                {
                    MenuCategory.Create("Entrada", "restaurant", displayOrder: 1, isRequired: true, allowsMultiple: false, usesDailyBasePrice: false),
                    MenuCategory.Create("Principio", "skillet", displayOrder: 2, isRequired: true, allowsMultiple: false, usesDailyBasePrice: false),
                    MenuCategory.Create("Proteína", "set_meal", displayOrder: 3, isRequired: true, allowsMultiple: false, usesDailyBasePrice: true),
                    MenuCategory.Create("Bebida", "local_bar", displayOrder: 4, isRequired: false, allowsMultiple: false, usesDailyBasePrice: false)
                };

                await context.MenuCategories.AddRangeAsync(categories, cancellationToken);
                await context.SaveChangesAsync(cancellationToken);
            }

            // 2. Mesas iniciales del restaurante (M1 - M10)
            if (!await context.Tables.AnyAsync(cancellationToken))
            {
                var tables = Enumerable.Range(1, 10)
                    .Select(n => Table.Create(n, capacity: n is 3 or 4 ? 2 : 4))
                    .ToList();

                await context.Tables.AddRangeAsync(tables, cancellationToken);
                await context.SaveChangesAsync(cancellationToken);
            }

            // 3. Productos iniciales y Menú del Día de ejemplo si aún no existe ninguno
            if (!await context.DailyMenus.AnyAsync(cancellationToken))
            {
                var categories = await context.MenuCategories.ToListAsync(cancellationToken);
                var entrada = categories.FirstOrDefault(c => c.Name == "Entrada");
                var principio = categories.FirstOrDefault(c => c.Name == "Principio");
                var proteina = categories.FirstOrDefault(c => c.Name == "Proteína");
                var bebida = categories.FirstOrDefault(c => c.Name == "Bebida");

                var defaultProducts = new List<Product>
                {
                    Product.Create("Sopa", "Sopa del día", 0m, entrada?.Id, "soup_kitchen"),
                    Product.Create("Fruta", "Porción de fruta fresca", 0m, entrada?.Id, "nutrition"),
                    Product.Create("Frijol", "Frijol casero", 0m, principio?.Id, "grain"),
                    Product.Create("Fideos", "Fideos guisados", 0m, principio?.Id, "ramen_dining"),
                    Product.Create("Carne de Res", "Carne de res asada o sudada", 0m, proteina?.Id, "kebab_dining"),
                    Product.Create("Pollo sudado", "Pollo sudado tradicional", 0m, proteina?.Id, "egg_alt"),
                    Product.Create("Jugo Natural", "Jugo natural del día", 0m, bebida?.Id, "local_bar"),
                    Product.Create("Limonada", "Limonada fresca", 0m, bebida?.Id, "local_bar")
                };

                var existingProducts = await context.Products.ToListAsync(cancellationToken);
                var selectedProductIds = new List<Guid>();

                foreach (var candidate in defaultProducts)
                {
                    var match = existingProducts.FirstOrDefault(p =>
                        string.Equals(p.Name, candidate.Name, StringComparison.OrdinalIgnoreCase));

                    if (match == null)
                    {
                        await context.Products.AddAsync(candidate, cancellationToken);
                        selectedProductIds.Add(candidate.Id);
                    }
                    else
                    {
                        if (!match.CategoryId.HasValue && candidate.CategoryId.HasValue)
                            match.AssignCategory(candidate.CategoryId.Value);

                        selectedProductIds.Add(match.Id);
                    }
                }

                await context.SaveChangesAsync(cancellationToken);

                var today = RestaurantClock.Today();
                var dailyMenu = DailyMenu.Create(
                    today,
                    basePrice: 15000m,
                    title: "Menú del Día",
                    notes: "Incluye arroz, ensalada y sobremesa");

                dailyMenu.ReplaceItems(selectedProductIds);

                await context.DailyMenus.AddAsync(dailyMenu, cancellationToken);
                await context.SaveChangesAsync(cancellationToken);
            }

            // 4. Personal inicial con PIN por rol si aún no hay usuarios registrados
            if (!await context.StaffUsers.AnyAsync(cancellationToken))
            {
                var staff = new[]
                {
                    StaffUser.Create("Administrador", StaffRole.Admin, "1234"),
                    StaffUser.Create("Mesero 1", StaffRole.Waiter, "1111"),
                    StaffUser.Create("Cocina", StaffRole.Kitchen, "2222"),
                    StaffUser.Create("Caja", StaffRole.Cashier, "3333")
                };

                await context.StaffUsers.AddRangeAsync(staff, cancellationToken);
                await context.SaveChangesAsync(cancellationToken);
            }
        }
    }
}
