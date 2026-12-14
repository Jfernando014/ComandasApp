using System.Reflection;
using ComandasApp.Application.Common;
using ComandasApp.Application.Features.Orders.Commands;
using ComandasApp.Application.Features.Tables.Queries;
using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Application.Interfaces.Services;
using ComandasApp.Domain.Common.Exceptions;
using ComandasApp.Domain.Entities;

namespace ComandasApp.Test.Application
{
    public class OrderAndTableHandlersTests
    {
        [Fact]
        public async Task CreateOrder_ComputesAuthoritativeDailyMenuPriceAndNotifiesSignalR()
        {
            var table = Table.Create(5, capacity: 4);
            var entradaCat = MenuCategory.Create("Entrada", "restaurant", 1, true, false, usesDailyBasePrice: false);
            var proteinaCat = MenuCategory.Create("Proteína", "set_meal", 3, true, false, usesDailyBasePrice: true);

            var sopa = Product.Create("Sopa", "Del día", 0m, entradaCat.Id, "soup_kitchen");
            SetPrivateProperty(sopa, nameof(Product.Category), entradaCat);

            var chuleta = Product.Create("Chuleta", "Especial", 3000m, proteinaCat.Id, "kebab_dining");
            SetPrivateProperty(chuleta, nameof(Product.Category), proteinaCat);

            var dailyMenu = DailyMenu.Create(RestaurantClock.Today(), 15000m);
            dailyMenu.ReplaceItems([sopa.Id, chuleta.Id]);

            var orderRepo = new FakeOrderRepository();
            var productRepo = new FakeProductRepository([sopa, chuleta]);
            var tableRepo = new FakeTableRepository([table]);
            var dailyMenuRepo = new FakeDailyMenuRepository(dailyMenu);
            var notifier = new FakeOrderNotificationService();

            var handler = new CreateOrderCommandHandler(orderRepo, productRepo, tableRepo, dailyMenuRepo, notifier);

            // Cliente intenta mandar un precio alterado (1m) — el servidor debe ignorarlo
            var command = new CreateOrderCommand(
                TableNumber: "5",
                CustomerName: "Mesa 5",
                Items:
                [
                    new CreateOrderItemInput(sopa.Id, 1, UnitPrice: 1m, Notes: null, PlateNumber: 1),
                    new CreateOrderItemInput(chuleta.Id, 1, UnitPrice: 1m, Notes: "Sin ensalada", PlateNumber: 1)
                ],
                TableId: table.Id,
                GuestCount: 1,
                Notes: "Para llevar");

            var orderId = await handler.Handle(command, CancellationToken.None);

            var saved = await orderRepo.GetByIdAsync(orderId);
            Assert.NotNull(saved);
            Assert.Equal(1001, saved!.OrderNumber);
            Assert.Equal(table.Id, saved.TableId);
            Assert.Equal(18000m, saved.GetTotalAmount()); // 15.000 base + 3.000 extra
            Assert.Equal("Para llevar", saved.Notes);
            Assert.Contains((orderId, "5"), notifier.CreatedEvents);
        }

        [Fact]
        public async Task CreateOrder_WhenDishIsSoldOut_ThrowsDomainException()
        {
            var table = Table.Create(2);
            var pollo = Product.Create("Pollo sudado", "", 0m);
            pollo.SetAvailability(false);

            var handler = new CreateOrderCommandHandler(
                new FakeOrderRepository(),
                new FakeProductRepository([pollo]),
                new FakeTableRepository([table]),
                new FakeDailyMenuRepository(null),
                new FakeOrderNotificationService());

            var command = new CreateOrderCommand(
                TableNumber: "2",
                CustomerName: "Mesa 2",
                Items: [new CreateOrderItemInput(pollo.Id, 1)],
                TableId: table.Id);

            await Assert.ThrowsAsync<DomainException>(() => handler.Handle(command, CancellationToken.None));
        }

        [Fact]
        public async Task AddItemsToOrder_AppendsPlatesUpdatesGuestCountAndNotifies()
        {
            var proteinaCat = MenuCategory.Create("Proteína", "set_meal", 3, true, false, usesDailyBasePrice: true);
            var carne = Product.Create("Carne de Res", "", 0m, proteinaCat.Id);
            SetPrivateProperty(carne, nameof(Product.Category), proteinaCat);

            var existingOrder = Order.Create("5", "Mesa 5", guestCount: 1, orderNumber: 1001);
            existingOrder.AddItem(carne.Id, 1, 15000m, plateNumber: 1);

            var orderRepo = new FakeOrderRepository([existingOrder]);
            var dailyMenu = DailyMenu.Create(RestaurantClock.Today(), 15000m);
            var notifier = new FakeOrderNotificationService();

            var handler = new AddItemsToOrderCommandHandler(
                orderRepo,
                new FakeProductRepository([carne]),
                new FakeDailyMenuRepository(dailyMenu),
                notifier);

            await handler.Handle(
                new AddItemsToOrderCommand(
                    existingOrder.Id,
                    [new CreateOrderItemInput(carne.Id, 1, Notes: "Bien asada", PlateNumber: 2)],
                    AdditionalGuests: 1),
                CancellationToken.None);

            Assert.Equal(2, existingOrder.GuestCount);
            Assert.Equal(30000m, existingOrder.GetTotalAmount());
            Assert.Equal(2, existingOrder.Items.Count);
            Assert.Contains((existingOrder.Id, "5"), notifier.UpdatedEvents);
        }

        [Fact]
        public async Task CancelOrder_CancelsAndNotifiesSignalR()
        {
            var order = Order.Create("3", "Mesa 3", orderNumber: 1002);
            var orderRepo = new FakeOrderRepository([order]);
            var notifier = new FakeOrderNotificationService();

            var handler = new CancelOrderCommandHandler(orderRepo, notifier);
            var result = await handler.Handle(new CancelOrderCommand(order.Id), CancellationToken.None);

            Assert.True(result);
            Assert.Equal(OrderStatus.Cancelled, order.Status);
            Assert.Contains((order.Id, "Cancelled"), notifier.StatusEvents);
        }

        [Fact]
        public async Task GetTablesQuery_MapsLibrePidiendoEsperaListoAndDemoraStatuses()
        {
            var t1 = Table.Create(1, 4); // Libre
            var t2 = Table.Create(2, 4); // Pidiendo
            var t3 = Table.Create(3, 2); // Espera
            var t4 = Table.Create(4, 2); // Listo
            var t5 = Table.Create(5, 4); // Demora (>= 15m)

            var o2 = Order.Create("2", tableId: t2.Id, guestCount: 2, orderNumber: 1001);
            o2.AddItem(Guid.NewGuid(), 2, 15000m);

            var o3 = Order.Create("3", tableId: t3.Id, guestCount: 1, orderNumber: 1002);
            o3.AddItem(Guid.NewGuid(), 1, 15000m);
            o3.ChangeStatus(OrderStatus.Preparing);

            var o4 = Order.Create("4", tableId: t4.Id, guestCount: 3, orderNumber: 1003);
            o4.AddItem(Guid.NewGuid(), 3, 15000m);
            o4.ChangeStatus(OrderStatus.Preparing);
            o4.ChangeStatus(OrderStatus.Ready);

            var o5 = Order.Create("5", tableId: t5.Id, guestCount: 2, orderNumber: 1004);
            o5.AddItem(Guid.NewGuid(), 2, 15000m);
            SetPrivateProperty(o5, nameof(Order.CreatedAt), DateTime.UtcNow.AddMinutes(-20));

            var handler = new GetTablesQueryHandler(
                new FakeTableRepository([t1, t2, t3, t4, t5]),
                new FakeOrderRepository([o2, o3, o4, o5]));

            var result = await handler.Handle(new GetTablesQuery(OnlyActive: true, DelayThresholdMinutes: 15), CancellationToken.None);

            Assert.Equal(5, result.Count);
            Assert.Equal("Libre", result.Single(t => t.Number == 1).Status);

            var dto2 = result.Single(t => t.Number == 2);
            Assert.Equal("Pidiendo", dto2.Status);
            Assert.Equal(30000m, dto2.TotalAmount);
            Assert.Equal(2, dto2.GuestCount);

            Assert.Equal("Espera", result.Single(t => t.Number == 3).Status);
            Assert.Equal("Listo", result.Single(t => t.Number == 4).Status);
            Assert.Equal("Demora", result.Single(t => t.Number == 5).Status);
        }

        private static void SetPrivateProperty<T>(object target, string propertyName, T value)
        {
            var prop = target.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!;
            prop.SetValue(target, value);
        }

        private sealed class FakeOrderRepository : IOrderRepository
        {
            private readonly List<Order> _orders;
            public FakeOrderRepository(IEnumerable<Order>? seed = null) => _orders = seed?.ToList() ?? new();

            public Task AddAsync(Order order, CancellationToken cancellationToken = default)
            {
                _orders.Add(order);
                return Task.CompletedTask;
            }

            public Task<Order?> GetActiveOrderByTableIdAsync(Guid tableId, CancellationToken cancellationToken = default) =>
                Task.FromResult(_orders.FirstOrDefault(o => o.TableId == tableId && o.Status is not OrderStatus.Delivered and not OrderStatus.Cancelled));

            public Task<IEnumerable<Order>> GetAllActiveOrdersAsync(CancellationToken cancellationToken = default) =>
                Task.FromResult<IEnumerable<Order>>(_orders.Where(o => o.Status is not OrderStatus.Delivered and not OrderStatus.Cancelled).ToList());

            public Task<List<Order>> GetOrdersByDateRangeAsync(DateTime utcStart, DateTime utcEnd, CancellationToken cancellationToken = default) =>
                Task.FromResult(_orders.Where(o => o.CreatedAt >= utcStart && o.CreatedAt < utcEnd).OrderByDescending(o => o.CreatedAt).ToList());

            public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
                Task.FromResult(_orders.FirstOrDefault(o => o.Id == id));

            public Task<int> GetNextOrderNumberAsync(CancellationToken cancellationToken = default) =>
                Task.FromResult(_orders.Count == 0 ? 1001 : _orders.Max(o => o.OrderNumber) + 1);

            public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
            public Task UpdateAsync(Order order, CancellationToken cancellationToken = default) => Task.CompletedTask;
        }

        private sealed class FakeProductRepository : IProductRepository
        {
            private readonly List<Product> _products;
            public FakeProductRepository(IEnumerable<Product> seed) => _products = seed.ToList();

            public Task AddAsync(Product product, CancellationToken cancellationToken = default) { _products.Add(product); return Task.CompletedTask; }
            public Task<Product?> FindByNameAndCategoryAsync(string name, Guid? categoryId, CancellationToken cancellationToken = default) => Task.FromResult(_products.FirstOrDefault(p => p.Name == name && p.CategoryId == categoryId));
            public Task<List<Product>> GetAllAsync(bool onlyAvailable = false, CancellationToken cancellationToken = default) => Task.FromResult(onlyAvailable ? _products.Where(p => p.IsAvailable).ToList() : _products.ToList());
            public Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_products.FirstOrDefault(p => p.Id == id));
            public Task<List<Product>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default) => Task.FromResult(_products.Where(p => ids.Contains(p.Id)).ToList());
            public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
            public Task UpdateAsync(Product product, CancellationToken cancellationToken = default) => Task.CompletedTask;
        }

        private sealed class FakeTableRepository : ITableRepository
        {
            private readonly List<Table> _tables;
            public FakeTableRepository(IEnumerable<Table> seed) => _tables = seed.ToList();

            public Task AddAsync(Table table, CancellationToken cancellationToken = default) { _tables.Add(table); return Task.CompletedTask; }
            public Task<List<Table>> GetAllAsync(bool onlyActive = false, CancellationToken cancellationToken = default) => Task.FromResult(onlyActive ? _tables.Where(t => t.IsActive).ToList() : _tables.ToList());
            public Task<Table?> GetByCodeAsync(string code, CancellationToken cancellationToken = default) => Task.FromResult(_tables.FirstOrDefault(t => string.Equals(t.Code, code, StringComparison.OrdinalIgnoreCase)));
            public Task<Table?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_tables.FirstOrDefault(t => t.Id == id));
            public Task<Table?> GetByNumberAsync(int number, CancellationToken cancellationToken = default) => Task.FromResult(_tables.FirstOrDefault(t => t.Number == number));
            public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
            public Task UpdateAsync(Table table, CancellationToken cancellationToken = default) => Task.CompletedTask;
        }

        private sealed class FakeDailyMenuRepository : IDailyMenuRepository
        {
            private readonly DailyMenu? _menu;
            public FakeDailyMenuRepository(DailyMenu? menu) => _menu = menu;

            public Task AddAsync(DailyMenu dailyMenu, CancellationToken cancellationToken = default) => Task.CompletedTask;
            public Task<DailyMenu?> GetByDateAsync(DateOnly date, CancellationToken cancellationToken = default) => Task.FromResult(_menu?.Date == date ? _menu : null);
            public Task<DailyMenu?> GetLatestAsync(CancellationToken cancellationToken = default) => Task.FromResult(_menu);
            public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
            public Task UpdateAsync(DailyMenu dailyMenu, CancellationToken cancellationToken = default) => Task.CompletedTask;
        }

        private sealed class FakeOrderNotificationService : IOrderNotificationService
        {
            public List<(Guid OrderId, string TableNumber)> CreatedEvents { get; } = new();
            public List<(Guid OrderId, string NewStatus)> StatusEvents { get; } = new();
            public List<(Guid OrderId, string TableNumber)> UpdatedEvents { get; } = new();

            public Task NotifyOrderCreatedAsync(Guid orderId, string tableNumber)
            {
                CreatedEvents.Add((orderId, tableNumber));
                return Task.CompletedTask;
            }

            public Task NotifyOrderStatusChangedAsync(Guid orderId, string newStatus)
            {
                StatusEvents.Add((orderId, newStatus));
                return Task.CompletedTask;
            }

            public Task NotifyOrderUpdatedAsync(Guid orderId, string tableNumber)
            {
                UpdatedEvents.Add((orderId, tableNumber));
                return Task.CompletedTask;
            }
        }
    }
}
