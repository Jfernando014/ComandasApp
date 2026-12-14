using ComandasApp.Application.Features.Orders.Commands;
using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Application.Interfaces.Services;
using ComandasApp.Contracts.Orders;
using ComandasApp.Domain.Common.Exceptions;
using ComandasApp.Domain.Entities;

namespace ComandasApp.Test.Application
{
    public class KitchenBoardTests
    {
        [Fact]
        public void IsDelayed_ReturnsTrueOnlyForActiveOverdueOrders()
        {
            var now = new DateTime(2026, 12, 12, 17, 30, 0, DateTimeKind.Utc);

            var delayedPending = new OrderDto { Status = "PENDING", CreatedAt = now.AddMinutes(-16) };
            var delayedPreparing = new OrderDto { Status = "PREPARING", CreatedAt = now.AddMinutes(-20) };
            var freshPending = new OrderDto { Status = "PENDING", CreatedAt = now.AddMinutes(-5) };
            var oldReady = new OrderDto { Status = "READY", CreatedAt = now.AddMinutes(-30) };

            Assert.True(KitchenBoardHelper.IsDelayed(delayedPending, 15, now));
            Assert.Equal("Demora", KitchenBoardHelper.GetDisplayStatus(delayedPending, 15, now));

            Assert.True(KitchenBoardHelper.IsDelayed(delayedPreparing, 15, now));
            Assert.False(KitchenBoardHelper.IsDelayed(freshPending, 15, now));
            Assert.Equal("Nuevo", KitchenBoardHelper.GetDisplayStatus(freshPending, 15, now));

            Assert.False(KitchenBoardHelper.IsDelayed(oldReady, 15, now));
            Assert.Equal("Listo", KitchenBoardHelper.GetDisplayStatus(oldReady, 15, now));
        }

        [Fact]
        public void SortOrders_PriorityMode_OrdersDelayedThenPendingThenPreparing()
        {
            var now = new DateTime(2026, 12, 12, 17, 30, 0, DateTimeKind.Utc);

            var preparingFresh = new OrderDto { Id = Guid.NewGuid(), TableNumber = "1", Status = "PREPARING", CreatedAt = now.AddMinutes(-10) };
            var pendingFresh = new OrderDto { Id = Guid.NewGuid(), TableNumber = "2", Status = "PENDING", CreatedAt = now.AddMinutes(-3) };
            var preparingDelayed = new OrderDto { Id = Guid.NewGuid(), TableNumber = "3", Status = "PREPARING", CreatedAt = now.AddMinutes(-22) };

            var sorted = KitchenBoardHelper.SortOrders([preparingFresh, pendingFresh, preparingDelayed], "priority", 15, now);

            Assert.Equal(["3", "2", "1"], sorted.Select(o => o.TableNumber).ToArray());
        }

        [Fact]
        public void BuildPrepSummary_AggregatesActiveOrdersAndExcludesReadyOrCancelled()
        {
            var orders = new List<OrderDto>
            {
                new()
                {
                    Status = "PENDING",
                    Items =
                    [
                        new OrderItemDto { ProductName = "Sopa", CategoryName = "Entrada", Quantity = 2 },
                        new OrderItemDto { ProductName = "Carne de Res", CategoryName = "Proteína", Quantity = 2 }
                    ]
                },
                new()
                {
                    Status = "PREPARING",
                    Items =
                    [
                        new OrderItemDto { ProductName = "Sopa", CategoryName = "Entrada", Quantity = 1 },
                        new OrderItemDto { ProductName = "Frijol", CategoryName = "Principio", Quantity = 1 },
                        new OrderItemDto { ProductName = "Pollo sudado", CategoryName = "Proteína", Quantity = 1 }
                    ]
                },
                new()
                {
                    Status = "READY",
                    Items =
                    [
                        new OrderItemDto { ProductName = "Sopa", CategoryName = "Entrada", Quantity = 5 }
                    ]
                }
            };

            var summary = KitchenBoardHelper.BuildPrepSummary(orders);

            Assert.Equal(4, summary.Count);
            Assert.Equal(("Entrada", "Sopa", 3), (summary[0].CategoryName, summary[0].ProductName, summary[0].TotalQuantity));
            Assert.Equal(("Principio", "Frijol", 1), (summary[1].CategoryName, summary[1].ProductName, summary[1].TotalQuantity));
            Assert.Equal(("Proteína", "Carne de Res", 2), (summary[2].CategoryName, summary[2].ProductName, summary[2].TotalQuantity));
            Assert.Equal(("Proteína", "Pollo sudado", 1), (summary[3].CategoryName, summary[3].ProductName, summary[3].TotalQuantity));
        }

        [Fact]
        public async Task UpdateOrderStatusHandler_FullKitchenFlow_TransitionsAndNotifies()
        {
            var order = Order.Create("7", "Mesa 7", orderNumber: 1010);
            var repo = new InMemoryOrderRepository(order);
            var notifier = new RecordingNotificationService();
            var handler = new UpdateOrderStatusCommandHandler(repo, notifier);

            await handler.Handle(new UpdateOrderStatusCommand(order.Id, OrderStatus.Preparing), CancellationToken.None);
            await handler.Handle(new UpdateOrderStatusCommand(order.Id, OrderStatus.Ready), CancellationToken.None);
            await handler.Handle(new UpdateOrderStatusCommand(order.Id, OrderStatus.Delivered), CancellationToken.None);

            Assert.Equal(OrderStatus.Delivered, order.Status);
            Assert.NotNull(order.StartedPreparingAt);
            Assert.NotNull(order.ReadyAt);
            Assert.NotNull(order.DeliveredAt);
            Assert.Equal(["Preparing", "Ready", "Delivered"], notifier.Statuses);
        }

        [Fact]
        public async Task UpdateOrderStatusHandler_InvalidTransitionOrMissingOrder_ThrowsDomainException()
        {
            var order = Order.Create("8", "Mesa 8");
            var repo = new InMemoryOrderRepository(order);
            var handler = new UpdateOrderStatusCommandHandler(repo, new RecordingNotificationService());

            await Assert.ThrowsAsync<DomainException>(() =>
                handler.Handle(new UpdateOrderStatusCommand(order.Id, OrderStatus.Delivered), CancellationToken.None));

            await Assert.ThrowsAsync<DomainException>(() =>
                handler.Handle(new UpdateOrderStatusCommand(Guid.NewGuid(), OrderStatus.Preparing), CancellationToken.None));
        }

        private sealed class InMemoryOrderRepository : IOrderRepository
        {
            private readonly List<Order> _orders;
            public InMemoryOrderRepository(params Order[] orders) => _orders = orders.ToList();

            public Task AddAsync(Order order, CancellationToken cancellationToken = default) { _orders.Add(order); return Task.CompletedTask; }
            public Task<Order?> GetActiveOrderByTableIdAsync(Guid tableId, CancellationToken cancellationToken = default) => Task.FromResult(_orders.FirstOrDefault(o => o.TableId == tableId));
            public Task<IEnumerable<Order>> GetAllActiveOrdersAsync(CancellationToken cancellationToken = default) => Task.FromResult<IEnumerable<Order>>(_orders);
            public Task<List<Order>> GetOrdersByDateRangeAsync(DateTime utcStart, DateTime utcEnd, CancellationToken cancellationToken = default) =>
                Task.FromResult(_orders.Where(o => o.CreatedAt >= utcStart && o.CreatedAt < utcEnd).ToList());
            public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_orders.FirstOrDefault(o => o.Id == id));
            public Task<int> GetNextOrderNumberAsync(CancellationToken cancellationToken = default) => Task.FromResult(1001);
            public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
            public Task UpdateAsync(Order order, CancellationToken cancellationToken = default) => Task.CompletedTask;
        }

        private sealed class RecordingNotificationService : IOrderNotificationService
        {
            public List<string> Statuses { get; } = new();
            public Task NotifyOrderCreatedAsync(Guid orderId, string tableNumber) => Task.CompletedTask;
            public Task NotifyOrderStatusChangedAsync(Guid orderId, string newStatus)
            {
                Statuses.Add(newStatus);
                return Task.CompletedTask;
            }
        }
    }
}
