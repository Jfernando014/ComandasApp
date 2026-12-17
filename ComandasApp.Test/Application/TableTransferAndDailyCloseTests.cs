using ComandasApp.Application.Features.Orders.Commands;
using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Application.Interfaces.Services;
using ComandasApp.Contracts.Analytics;
using ComandasApp.Contracts.Orders;
using ComandasApp.Domain.Common.Exceptions;
using ComandasApp.Domain.Entities;

namespace ComandasApp.Test.Application
{
    public class TableTransferAndDailyCloseTests
    {
        [Fact]
        public void Order_TransferToTable_MovesActiveOrderAndEnforcesInvariants()
        {
            var m2 = Table.Create(2, 4);
            var m8 = Table.Create(8, 6);
            var inactiveTable = Table.Create(9, 4);
            inactiveTable.SetActive(false);

            var order = Order.Create("2", "Mesa 2", tableId: m2.Id, orderNumber: 1020);
            order.AddItem(Guid.NewGuid(), 1, 15000m);

            // Misma mesa -> error
            Assert.Throws<DomainException>(() => order.TransferToTable(m2));
            // Mesa inactiva -> error
            Assert.Throws<DomainException>(() => order.TransferToTable(inactiveTable));

            // Transferencia válida
            order.TransferToTable(m8);
            Assert.Equal(m8.Id, order.TableId);
            Assert.Equal("8", order.TableNumber);
            Assert.Equal("Mesa 8", order.CustomerName);

            // Orden ya entregada -> no se puede transferir
            order.CompleteWithPayment(PaymentMethod.Cash, 15000m);
            Assert.Throws<DomainException>(() => order.TransferToTable(m2));
        }

        [Fact]
        public async Task TransferOrderTableHandler_MovesToFreeTableAndBlocksOccupiedTable()
        {
            var m1 = Table.Create(1);
            var m2 = Table.Create(2);
            var m3 = Table.Create(3);

            var order1 = Order.Create("1", tableId: m1.Id, orderNumber: 1001);
            var order2 = Order.Create("2", tableId: m2.Id, orderNumber: 1002);

            var orderRepo = new FakeOrderRepo(order1, order2);
            var tableRepo = new FakeTableRepo(m1, m2, m3);
            var notifier = new FakeNotifier();

            var handler = new TransferOrderTableCommandHandler(orderRepo, tableRepo, notifier);

            // M2 ya ocupada -> DomainException
            await Assert.ThrowsAsync<DomainException>(() =>
                handler.Handle(new TransferOrderTableCommand(order1.Id, m2.Id), CancellationToken.None));

            // M3 libre -> éxito y notificación SignalR
            var moved = await handler.Handle(new TransferOrderTableCommand(order1.Id, m3.Id), CancellationToken.None);
            Assert.True(moved);
            Assert.Equal(m3.Id, order1.TableId);
            Assert.Equal("3", order1.TableNumber);
            Assert.Contains((order1.Id, "3"), notifier.UpdatedEvents);
        }

        [Fact]
        public void DailyCloseFormatter_WhatsAppSummary_IncludesTotalsBreakdownAndTopDishes()
        {
            var day = new OrderHistoryDayDto
            {
                Date = new DateOnly(2026, 12, 17),
                TotalOrders = 2,
                PaidOrders = 2,
                CancelledOrders = 1,
                TotalRevenue = 45000m,
                CashTotal = 30000m,
                CardTotal = 0m,
                TransferTotal = 15000m,
                Orders =
                [
                    new OrderDto
                    {
                        OrderNumber = 1001,
                        TableNumber = "5",
                        Status = "Delivered",
                        TotalAmount = 30000m,
                        Items = [new OrderItemDto { ProductName = "Sancocho", Quantity = 2 }]
                    },
                    new OrderDto
                    {
                        OrderNumber = 1002,
                        TableNumber = "2",
                        Status = "Delivered",
                        TotalAmount = 15000m,
                        Items = [new OrderItemDto { ProductName = "Sancocho", Quantity = 1 }, new OrderItemDto { ProductName = "Pollo sudado", Quantity = 1 }]
                    },
                    new OrderDto
                    {
                        OrderNumber = 1003,
                        TableNumber = "3",
                        Status = "Cancelled",
                        TotalAmount = 15000m,
                        Items = [new OrderItemDto { ProductName = "Churrasco", Quantity = 5 }]
                    }
                ]
            };

            var summary = DailyCloseFormatter.FormatWhatsAppSummary(day);

            Assert.Contains("Cierre de Caja", summary);
            Assert.Contains("Pedidos válidos:* 2", summary);
            Assert.Contains("Cancelados:* 1", summary);
            Assert.Contains("Efectivo:", summary);
            Assert.Contains("Transferencia:", summary);
            Assert.Contains("Sancocho: 3 uds", summary);
            Assert.DoesNotContain("Churrasco", summary);
        }

        [Fact]
        public void DailyCloseFormatter_Csv_EscapesSpecialCharactersCleanly()
        {
            var day = new OrderHistoryDayDto
            {
                Date = new DateOnly(2026, 12, 17),
                Orders =
                [
                    new OrderDto
                    {
                        OrderNumber = 1005,
                        TableNumber = "4",
                        Status = "Delivered",
                        GuestCount = 2,
                        TotalAmount = 30000m,
                        IsPaid = true,
                        CreatedAt = new DateTime(2026, 12, 17, 17, 30, 0, DateTimeKind.Utc),
                        Payment = new PaymentDto
                        {
                            MethodLabel = "Transferencia",
                            Reference = "Nequi, ref \"A1\""
                        }
                    }
                ]
            };

            var csv = DailyCloseFormatter.FormatCsv(day);
            var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);

            Assert.Equal(2, lines.Length);
            Assert.StartsWith("Fecha,Consecutivo,Mesa,Hora,Estado", lines[0]);
            Assert.Contains("2026-12-17,#1005,Mesa 4", lines[1]);
            Assert.Contains("\"Nequi, ref \"\"A1\"\"\"", lines[1]);
            Assert.Contains("30000", lines[1]);
        }

        private sealed class FakeOrderRepo : IOrderRepository
        {
            private readonly List<Order> _orders;
            public FakeOrderRepo(params Order[] orders) => _orders = orders.ToList();
            public Task AddAsync(Order order, CancellationToken ct = default) { _orders.Add(order); return Task.CompletedTask; }
            public Task<Order?> GetActiveOrderByTableIdAsync(Guid tableId, CancellationToken ct = default) => Task.FromResult(_orders.FirstOrDefault(o => o.TableId == tableId && o.Status is not OrderStatus.Delivered and not OrderStatus.Cancelled));
            public Task<IEnumerable<Order>> GetAllActiveOrdersAsync(CancellationToken ct = default) => Task.FromResult<IEnumerable<Order>>(_orders);
            public Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(_orders.FirstOrDefault(o => o.Id == id));
            public Task<int> GetNextOrderNumberAsync(CancellationToken ct = default) => Task.FromResult(1001);
            public Task<List<Order>> GetOrdersByDateRangeAsync(DateTime utcStart, DateTime utcEnd, CancellationToken ct = default) => Task.FromResult(new List<Order>());
            public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
            public Task UpdateAsync(Order order, CancellationToken ct = default) => Task.CompletedTask;
        }

        private sealed class FakeTableRepo : ITableRepository
        {
            private readonly List<Table> _tables;
            public FakeTableRepo(params Table[] tables) => _tables = tables.ToList();
            public Task AddAsync(Table table, CancellationToken ct = default) { _tables.Add(table); return Task.CompletedTask; }
            public Task<List<Table>> GetAllAsync(bool onlyActive = false, CancellationToken ct = default) => Task.FromResult(_tables);
            public Task<Table?> GetByCodeAsync(string code, CancellationToken ct = default) => Task.FromResult(_tables.FirstOrDefault(t => t.Code == code));
            public Task<Table?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(_tables.FirstOrDefault(t => t.Id == id));
            public Task<Table?> GetByNumberAsync(int number, CancellationToken ct = default) => Task.FromResult(_tables.FirstOrDefault(t => t.Number == number));
            public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
            public Task UpdateAsync(Table table, CancellationToken ct = default) => Task.CompletedTask;
        }

        private sealed class FakeNotifier : IOrderNotificationService
        {
            public List<(Guid OrderId, string TableNumber)> UpdatedEvents { get; } = new();
            public Task NotifyOrderCreatedAsync(Guid orderId, string tableNumber) => Task.CompletedTask;
            public Task NotifyOrderStatusChangedAsync(Guid orderId, string newStatus) => Task.CompletedTask;
            public Task NotifyOrderUpdatedAsync(Guid orderId, string tableNumber) { UpdatedEvents.Add((orderId, tableNumber)); return Task.CompletedTask; }
        }
    }
}
