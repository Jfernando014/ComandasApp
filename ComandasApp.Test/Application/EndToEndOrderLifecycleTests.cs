using System.Reflection;
using ComandasApp.Application.Common;
using ComandasApp.Application.Features.Analytics.Queries;
using ComandasApp.Application.Features.DailyMenus.Commands;
using ComandasApp.Application.Features.DailyMenus.Services;
using ComandasApp.Application.Features.Orders.Commands;
using ComandasApp.Application.Features.Orders.Queries;
using ComandasApp.Application.Features.Tables.Queries;
using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Application.Interfaces.Services;
using ComandasApp.Domain.Common.Exceptions;
using ComandasApp.Domain.Entities;

namespace ComandasApp.Test.Application
{
    public class EndToEndOrderLifecycleTests
    {
        [Fact]
        public async Task FullDailyMenuRestaurantLifecycle_FromWhatsAppMenuToCashierAndStats_Succeeds()
        {
            var today = RestaurantClock.Today();
            var mesa5 = Table.Create(5, capacity: 4);

            var categoriesRepo = new InMemoryCategoryRepo();
            var productsRepo = new InMemoryProductRepo(categoriesRepo);
            var dailyMenuRepo = new InMemoryDailyMenuRepo(productsRepo);
            var tableRepo = new InMemoryTableRepo(mesa5);
            var orderRepo = new InMemoryOrderRepo(productsRepo);
            var notifier = new InMemoryNotifier();

            // 1. Parsear y publicar Menú del Día desde un mensaje de WhatsApp
            var whatsAppMessage = """
                🍽️ *Menú del Día*
                💰 Precio: $15.000
                Entrada: Sancocho, Fruta
                Principio: Frijol, Fideos
                Proteína: Carne de Res, Chuleta (+$3.000)
                Bebida: Jugo de Lulo
                """;

            var parsed = WhatsAppMenuParser.Parse(whatsAppMessage);
            var publishCmd = new PublishDailyMenuCommand(
                Date: today,
                BasePrice: parsed.BasePrice!.Value,
                Title: parsed.Title,
                Notes: parsed.Notes,
                Sections: parsed.Sections.Select(s => new DailyMenuSectionInput(
                    s.CategoryName,
                    s.Dishes.Select(d => new DailyMenuDishInput(d.Name, d.ExtraPrice, null, d.SuggestedIcon)).ToList()
                )).ToList(),
                SourceText: whatsAppMessage);

            var publishHandler = new PublishDailyMenuCommandHandler(dailyMenuRepo, categoriesRepo, productsRepo, notifier);
            var publishedMenu = await publishHandler.Handle(publishCmd, CancellationToken.None);

            Assert.Equal(15000m, publishedMenu.BasePrice);
            Assert.Contains(today, notifier.MenuUpdatedDates);

            var sancocho = publishedMenu.Sections.SelectMany(s => s.Items).Single(i => i.ProductName == "Sancocho");
            var fruta = publishedMenu.Sections.SelectMany(s => s.Items).Single(i => i.ProductName == "Fruta");
            var frijol = publishedMenu.Sections.SelectMany(s => s.Items).Single(i => i.ProductName == "Frijol");
            var chuleta = publishedMenu.Sections.SelectMany(s => s.Items).Single(i => i.ProductName == "Chuleta");
            var carne = publishedMenu.Sections.SelectMany(s => s.Items).Single(i => i.ProductName == "Carne de Res");

            // 2. Agotar Fruta en vivo y verificar que no se puede ordenar
            var toggleHandler = new ToggleDailyMenuItemAvailabilityCommandHandler(dailyMenuRepo, productsRepo, notifier);
            var frutaAfterToggle = await toggleHandler.Handle(new ToggleDailyMenuItemAvailabilityCommand(fruta.ProductId, today), CancellationToken.None);
            Assert.False(frutaAfterToggle);

            var createOrderHandler = new CreateOrderCommandHandler(orderRepo, productsRepo, tableRepo, dailyMenuRepo, notifier);
            await Assert.ThrowsAsync<DomainException>(() => createOrderHandler.Handle(
                new CreateOrderCommand("5", "Mesa 5", [new CreateOrderItemInput(fruta.ProductId, 1)], mesa5.Id),
                CancellationToken.None));

            // 3. Crear pedido en Mesa 5 (Plato #1: Sancocho + Frijol + Chuleta => $15.000 + $3.000 = $18.000)
            var orderId = await createOrderHandler.Handle(
                new CreateOrderCommand(
                    TableNumber: "5",
                    CustomerName: "Mesa 5",
                    Items:
                    [
                        new CreateOrderItemInput(sancocho.ProductId, 1, PlateNumber: 1),
                        new CreateOrderItemInput(frijol.ProductId, 1, PlateNumber: 1),
                        new CreateOrderItemInput(chuleta.ProductId, 1, Notes: "Sin grasa", PlateNumber: 1)
                    ],
                    TableId: mesa5.Id,
                    GuestCount: 1),
                CancellationToken.None);

            // 4. Ampliar comanda con un 2do comensal (Plato #2: Sancocho + Carne de Res => +$15.000 => Total $33.000)
            var addItemsHandler = new AddItemsToOrderCommandHandler(orderRepo, productsRepo, dailyMenuRepo, notifier);
            await addItemsHandler.Handle(
                new AddItemsToOrderCommand(
                    orderId,
                    [
                        new CreateOrderItemInput(sancocho.ProductId, 1, PlateNumber: 2),
                        new CreateOrderItemInput(carne.ProductId, 1, PlateNumber: 2)
                    ],
                    AdditionalGuests: 1),
                CancellationToken.None);

            // Verificar estado de mesa en vivo: Pidiendo, 2 Pax, $33.000
            var tablesHandler = new GetTablesQueryHandler(tableRepo, orderRepo);
            var tablesMidService = await tablesHandler.Handle(new GetTablesQuery(), CancellationToken.None);
            var m5 = tablesMidService.Single();
            Assert.Equal("Pidiendo", m5.Status);
            Assert.Equal(2, m5.GuestCount);
            Assert.Equal(33000m, m5.TotalAmount);

            // 5. Cocina: Preparing -> Ready
            var statusHandler = new UpdateOrderStatusCommandHandler(orderRepo, notifier);
            await statusHandler.Handle(new UpdateOrderStatusCommand(orderId, OrderStatus.Preparing), CancellationToken.None);
            await statusHandler.Handle(new UpdateOrderStatusCommand(orderId, OrderStatus.Ready), CancellationToken.None);

            var tablesWhenReady = await tablesHandler.Handle(new GetTablesQuery(), CancellationToken.None);
            Assert.Equal("Listo", tablesWhenReady.Single().Status);

            // 6. Caja: Cobrar $33.000 con billete de $50.000 en efectivo => cambio $17.000 y mesa Libre
            var payHandler = new PayAndCloseOrderCommandHandler(orderRepo, notifier);
            var payment = await payHandler.Handle(
                new PayAndCloseOrderCommand(orderId, PaymentMethod.Cash, AmountReceived: 50000m),
                CancellationToken.None);

            Assert.Equal(33000m, payment.Amount);
            Assert.Equal(17000m, payment.ChangeAmount);
            Assert.Equal("Efectivo", payment.MethodLabel);

            var tablesAfterPay = await tablesHandler.Handle(new GetTablesQuery(), CancellationToken.None);
            Assert.Equal("Libre", tablesAfterPay.Single().Status);

            // 7. Verificar Historial del día y Estadísticas semanales
            var historyHandler = new GetOrderHistoryQueryHandler(orderRepo);
            var history = await historyHandler.Handle(new GetOrderHistoryQuery(today), CancellationToken.None);
            Assert.Equal(1, history.TotalOrders);
            Assert.Equal(1, history.PaidOrders);
            Assert.Equal(33000m, history.TotalRevenue);
            Assert.Equal(33000m, history.CashTotal);

            var statsHandler = new GetWeeklySalesStatsQueryHandler(orderRepo);
            var stats = await statsHandler.Handle(new GetWeeklySalesStatsQuery(today), CancellationToken.None);
            Assert.Equal(1, stats.TotalOrders);
            Assert.Equal(33000m, stats.TotalRevenue);
            Assert.NotNull(stats.StarDish);
            Assert.Equal("Sancocho", stats.StarDish!.ProductName);
            Assert.Equal(2, stats.StarDish.UnitsSold);
        }

        private static void SetProp(object target, string propName, object? value) =>
            target.GetType().GetProperty(propName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.SetValue(target, value);

        private sealed class InMemoryCategoryRepo : IMenuCategoryRepository
        {
            public List<MenuCategory> Items { get; } = new();
            public Task AddAsync(MenuCategory category, CancellationToken ct = default) { Items.Add(category); return Task.CompletedTask; }
            public Task<List<MenuCategory>> GetAllAsync(bool onlyActive = false, CancellationToken ct = default) => Task.FromResult(onlyActive ? Items.Where(c => c.IsActive).ToList() : Items.ToList());
            public Task<MenuCategory?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Items.FirstOrDefault(c => c.Id == id));
            public Task<MenuCategory?> GetByNameAsync(string name, CancellationToken ct = default) => Task.FromResult(Items.FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)));
            public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
            public Task UpdateAsync(MenuCategory category, CancellationToken ct = default) => Task.CompletedTask;
        }

        private sealed class InMemoryProductRepo : IProductRepository
        {
            private readonly InMemoryCategoryRepo _cats;
            public List<Product> Items { get; } = new();
            public InMemoryProductRepo(InMemoryCategoryRepo cats) => _cats = cats;

            private Product Hydrate(Product p)
            {
                if (p.CategoryId.HasValue)
                    SetProp(p, nameof(Product.Category), _cats.Items.FirstOrDefault(c => c.Id == p.CategoryId.Value));
                return p;
            }

            public Task AddAsync(Product product, CancellationToken ct = default) { Items.Add(Hydrate(product)); return Task.CompletedTask; }
            public Task<Product?> FindByNameAndCategoryAsync(string name, Guid? categoryId, CancellationToken ct = default) =>
                Task.FromResult(Items.Select(Hydrate).FirstOrDefault(p => p.CategoryId == categoryId && WhatsAppMenuParser.NormalizeText(p.Name) == WhatsAppMenuParser.NormalizeText(name)));
            public Task<List<Product>> GetAllAsync(bool onlyAvailable = false, CancellationToken ct = default) =>
                Task.FromResult(Items.Select(Hydrate).Where(p => !onlyAvailable || p.IsAvailable).ToList());
            public Task<Product?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
                Task.FromResult(Items.Select(Hydrate).FirstOrDefault(p => p.Id == id));
            public Task<List<Product>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default) =>
                Task.FromResult(Items.Select(Hydrate).Where(p => ids.Contains(p.Id)).ToList());
            public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
            public Task UpdateAsync(Product product, CancellationToken ct = default) { Hydrate(product); return Task.CompletedTask; }
        }

        private sealed class InMemoryDailyMenuRepo : IDailyMenuRepository
        {
            private readonly InMemoryProductRepo _products;
            private readonly List<DailyMenu> _menus = new();
            public InMemoryDailyMenuRepo(InMemoryProductRepo products) => _products = products;

            private DailyMenu? Hydrate(DailyMenu? menu)
            {
                if (menu is null) return null;
                foreach (var item in menu.Items)
                {
                    var prod = _products.Items.FirstOrDefault(p => p.Id == item.ProductId);
                    if (prod != null) SetProp(item, nameof(DailyMenuItem.Product), prod);
                }
                return menu;
            }

            public Task AddAsync(DailyMenu dailyMenu, CancellationToken ct = default) { _menus.Add(dailyMenu); return Task.CompletedTask; }
            public Task<DailyMenu?> GetByDateAsync(DateOnly date, CancellationToken ct = default) => Task.FromResult(Hydrate(_menus.FirstOrDefault(m => m.Date == date)));
            public Task<DailyMenu?> GetLatestAsync(CancellationToken ct = default) => Task.FromResult(Hydrate(_menus.OrderByDescending(m => m.Date).FirstOrDefault()));
            public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
            public Task UpdateAsync(DailyMenu dailyMenu, CancellationToken ct = default) => Task.CompletedTask;
        }

        private sealed class InMemoryTableRepo : ITableRepository
        {
            private readonly List<Table> _tables;
            public InMemoryTableRepo(params Table[] tables) => _tables = tables.ToList();

            public Task AddAsync(Table table, CancellationToken ct = default) { _tables.Add(table); return Task.CompletedTask; }
            public Task<List<Table>> GetAllAsync(bool onlyActive = false, CancellationToken ct = default) => Task.FromResult(onlyActive ? _tables.Where(t => t.IsActive).ToList() : _tables.ToList());
            public Task<Table?> GetByCodeAsync(string code, CancellationToken ct = default) => Task.FromResult(_tables.FirstOrDefault(t => string.Equals(t.Code, code, StringComparison.OrdinalIgnoreCase)));
            public Task<Table?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(_tables.FirstOrDefault(t => t.Id == id));
            public Task<Table?> GetByNumberAsync(int number, CancellationToken ct = default) => Task.FromResult(_tables.FirstOrDefault(t => t.Number == number));
            public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
            public Task UpdateAsync(Table table, CancellationToken ct = default) => Task.CompletedTask;
        }

        private sealed class InMemoryOrderRepo : IOrderRepository
        {
            private readonly InMemoryProductRepo _products;
            private readonly List<Order> _orders = new();
            public InMemoryOrderRepo(InMemoryProductRepo products) => _products = products;

            private Order? Hydrate(Order? order)
            {
                if (order is null) return null;
                foreach (var item in order.Items)
                {
                    var prod = _products.Items.FirstOrDefault(p => p.Id == item.ProductId);
                    if (prod != null) SetProp(item, nameof(OrderItem.Product), prod);
                }
                return order;
            }

            public Task AddAsync(Order order, CancellationToken ct = default) { _orders.Add(order); return Task.CompletedTask; }
            public Task<Order?> GetActiveOrderByTableIdAsync(Guid tableId, CancellationToken ct = default) =>
                Task.FromResult(Hydrate(_orders.FirstOrDefault(o => o.TableId == tableId && o.Status is not OrderStatus.Delivered and not OrderStatus.Cancelled)));
            public Task<IEnumerable<Order>> GetAllActiveOrdersAsync(CancellationToken ct = default) =>
                Task.FromResult<IEnumerable<Order>>(_orders.Where(o => o.Status is not OrderStatus.Delivered and not OrderStatus.Cancelled).Select(o => Hydrate(o)!).ToList());
            public Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
                Task.FromResult(Hydrate(_orders.FirstOrDefault(o => o.Id == id)));
            public Task<int> GetNextOrderNumberAsync(CancellationToken ct = default) =>
                Task.FromResult(_orders.Count == 0 ? 1001 : _orders.Max(o => o.OrderNumber) + 1);
            public Task<List<Order>> GetOrdersByDateRangeAsync(DateTime utcStart, DateTime utcEnd, CancellationToken ct = default) =>
                Task.FromResult(_orders.Where(o => o.CreatedAt >= utcStart && o.CreatedAt < utcEnd).Select(o => Hydrate(o)!).OrderByDescending(o => o.CreatedAt).ToList());
            public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
            public Task UpdateAsync(Order order, CancellationToken ct = default) => Task.CompletedTask;
        }

        private sealed class InMemoryNotifier : IOrderNotificationService
        {
            public List<DateOnly> MenuUpdatedDates { get; } = new();
            public Task NotifyOrderCreatedAsync(Guid orderId, string tableNumber) => Task.CompletedTask;
            public Task NotifyOrderStatusChangedAsync(Guid orderId, string newStatus) => Task.CompletedTask;
            public Task NotifyOrderUpdatedAsync(Guid orderId, string tableNumber) => Task.CompletedTask;
            public Task NotifyDailyMenuUpdatedAsync(DateOnly date) { MenuUpdatedDates.Add(date); return Task.CompletedTask; }
        }
    }
}
