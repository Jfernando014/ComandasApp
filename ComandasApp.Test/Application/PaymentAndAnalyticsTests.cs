using System.Reflection;
using ComandasApp.Application.Common;
using ComandasApp.Application.Features.Analytics.Queries;
using ComandasApp.Application.Features.Orders.Commands;
using ComandasApp.Application.Features.Orders.Queries;
using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Application.Interfaces.Services;
using ComandasApp.Domain.Common.Exceptions;
using ComandasApp.Domain.Entities;

namespace ComandasApp.Test.Application
{
    public class PaymentAndAnalyticsTests
    {
        [Fact]
        public void Payment_CashWithChange_CalculatesChangeAndRejectsInsufficientCash()
        {
            var orderId = Guid.NewGuid();
            var payment = Payment.Create(orderId, 30000m, PaymentMethod.Cash, amountReceived: 50000m);

            Assert.Equal(30000m, payment.Amount);
            Assert.Equal(50000m, payment.AmountReceived);
            Assert.Equal(20000m, payment.ChangeAmount);
            Assert.Equal(PaymentMethod.Cash, payment.Method);

            Assert.Throws<DomainException>(() =>
                Payment.Create(orderId, 30000m, PaymentMethod.Cash, amountReceived: 20000m));
        }

        [Fact]
        public void Order_CompleteWithPayment_MarksDeliveredAndPreventsDoublePaymentOrCancel()
        {
            var order = Order.Create("5", "Mesa 5", guestCount: 2, orderNumber: 1005);
            order.AddItem(Guid.NewGuid(), 2, 15000m);

            var payment = order.CompleteWithPayment(PaymentMethod.Transfer, reference: "NEQUI-9921");

            Assert.True(order.IsPaid);
            Assert.Equal(OrderStatus.Delivered, order.Status);
            Assert.NotNull(order.DeliveredAt);
            Assert.Equal(30000m, payment.Amount);
            Assert.Equal("NEQUI-9921", payment.Reference);

            Assert.Throws<DomainException>(() => order.CompleteWithPayment(PaymentMethod.Cash));
            Assert.Throws<DomainException>(() => order.Cancel());
        }

        [Fact]
        public void Order_CompleteWithPayment_RejectsCancelledOrEmptyOrder()
        {
            var emptyOrder = Order.Create("1");
            Assert.Throws<DomainException>(() => emptyOrder.CompleteWithPayment(PaymentMethod.Cash));

            var cancelledOrder = Order.Create("2");
            cancelledOrder.AddItem(Guid.NewGuid(), 1, 15000m);
            cancelledOrder.Cancel();
            Assert.Throws<DomainException>(() => cancelledOrder.CompleteWithPayment(PaymentMethod.Card));
        }

        [Fact]
        public async Task PayAndCloseOrderHandler_PersistsPaymentAndEmitsDeliveredNotification()
        {
            var order = Order.Create("4", "Mesa 4", orderNumber: 1012);
            order.AddItem(Guid.NewGuid(), 1, 18000m);

            var repo = new InMemoryOrderRepo(order);
            var notifier = new RecordingNotifier();
            var handler = new PayAndCloseOrderCommandHandler(repo, notifier);

            var dto = await handler.Handle(
                new PayAndCloseOrderCommand(order.Id, PaymentMethod.Cash, AmountReceived: 20000m),
                CancellationToken.None);

            Assert.Equal(18000m, dto.Amount);
            Assert.Equal(2000m, dto.ChangeAmount);
            Assert.Equal("Efectivo", dto.MethodLabel);
            Assert.Equal(OrderStatus.Delivered, order.Status);
            Assert.Contains((order.Id, "Delivered"), notifier.StatusEvents);
        }

        [Fact]
        public async Task GetOrderHistoryQuery_AggregatesDailyTotalsAndPaymentMethods()
        {
            var targetDate = new DateOnly(2026, 12, 14);
            var (dayStartUtc, _) = RestaurantClock.GetUtcRangeForDate(targetDate);

            var o1 = CreateSeededOrder("1", 1001, 15000m, dayStartUtc.AddHours(12), "Sancocho", "Entrada");
            o1.CompleteWithPayment(PaymentMethod.Cash, 20000m);

            var o2 = CreateSeededOrder("2", 1002, 15000m, dayStartUtc.AddHours(13), "Carne de Res", "Proteína", qty: 2);
            o2.CompleteWithPayment(PaymentMethod.Transfer, reference: "NEQUI-01");

            var o3 = CreateSeededOrder("3", 1003, 15000m, dayStartUtc.AddHours(14), "Pollo sudado", "Proteína");
            o3.Cancel();

            var handler = new GetOrderHistoryQueryHandler(new InMemoryOrderRepo(o1, o2, o3));
            var result = await handler.Handle(new GetOrderHistoryQuery(targetDate), CancellationToken.None);

            Assert.Equal(targetDate, result.Date);
            Assert.Equal(2, result.TotalOrders);
            Assert.Equal(2, result.PaidOrders);
            Assert.Equal(1, result.CancelledOrders);
            Assert.Equal(45000m, result.TotalRevenue);
            Assert.Equal(15000m, result.CashTotal);
            Assert.Equal(0m, result.CardTotal);
            Assert.Equal(30000m, result.TransferTotal);
            Assert.Equal(3, result.Orders.Count);
        }

        [Fact]
        public async Task GetWeeklySalesStatsQuery_ComputesComparisonPeakHourStarDishAndSeries()
        {
            var monday = new DateOnly(2026, 12, 14); // Lunes
            var prevMonday = monday.AddDays(-7);

            var (monUtc, _) = RestaurantClock.GetUtcRangeForDate(monday);
            var (wedUtc, _) = RestaurantClock.GetUtcRangeForDate(monday.AddDays(2));
            var (prevMonUtc, _) = RestaurantClock.GetUtcRangeForDate(prevMonday);

            // Semana anterior: 1 pedido de $15.000
            var prevOrder = CreateSeededOrder("1", 990, 15000m, prevMonUtc.AddHours(12), "Pollo sudado", "Proteína");
            prevOrder.CompleteWithPayment(PaymentMethod.Cash, 15000m);

            // Semana actual: 2 pedidos el lunes a las 12:xx pm + 1 pedido miércoles a la 1:xx pm ($60.000 total -> +300%)
            var curr1 = CreateSeededOrder("2", 1001, 15000m, monUtc.AddHours(12).AddMinutes(15), "Sancocho de Guineo", "Entrada", qty: 2);
            curr1.CompleteWithPayment(PaymentMethod.Cash, 30000m);

            var curr2 = CreateSeededOrder("3", 1002, 15000m, monUtc.AddHours(12).AddMinutes(40), "Sancocho de Guineo", "Entrada", qty: 1);
            curr2.CompleteWithPayment(PaymentMethod.Card);

            var curr3 = CreateSeededOrder("4", 1003, 15000m, wedUtc.AddHours(13).AddMinutes(10), "Carne de Res", "Proteína", qty: 1);
            curr3.CompleteWithPayment(PaymentMethod.Transfer);

            // Cancelado no debe sumar
            var cancelled = CreateSeededOrder("5", 1004, 50000m, wedUtc.AddHours(13).AddMinutes(30), "Churrasco", "Proteína", qty: 5);
            cancelled.Cancel();

            var handler = new GetWeeklySalesStatsQueryHandler(new InMemoryOrderRepo(prevOrder, curr1, curr2, curr3, cancelled));
            var stats = await handler.Handle(new GetWeeklySalesStatsQuery(monday.AddDays(2)), CancellationToken.None);

            Assert.Equal(monday, stats.WeekStart);
            Assert.Equal(monday.AddDays(6), stats.WeekEnd);
            Assert.Equal(3, stats.TotalOrders);
            Assert.Equal(60000m, stats.TotalRevenue);
            Assert.Equal(1, stats.PreviousWeekOrders);
            Assert.Equal(15000m, stats.PreviousWeekRevenue);
            Assert.Equal(300m, stats.RevenueChangePercent);
            Assert.Equal("12:00 pm - 1:00 pm", stats.PeakHourWindow);
            Assert.NotNull(stats.StarDish);
            Assert.Equal("Sancocho de Guineo", stats.StarDish!.ProductName);
            Assert.Equal(3, stats.StarDish.UnitsSold);

            Assert.Equal(7, stats.DailySeries.Count);
            Assert.Equal(45000m, stats.DailySeries[0].Revenue); // Lunes
            Assert.Equal(15000m, stats.DailySeries[2].Revenue); // Miércoles
            Assert.Equal(30000m, stats.PaymentBreakdown.Single(p => p.Method == "Cash").TotalAmount);
            Assert.Equal(15000m, stats.PaymentBreakdown.Single(p => p.Method == "Card").TotalAmount);
            Assert.Equal(15000m, stats.PaymentBreakdown.Single(p => p.Method == "Transfer").TotalAmount);
        }

        private static Order CreateSeededOrder(
            string tableNumber,
            int orderNumber,
            decimal unitPrice,
            DateTime createdAtUtc,
            string productName,
            string categoryName,
            int qty = 1)
        {
            var cat = MenuCategory.Create(categoryName);
            var prod = Product.Create(productName, "", unitPrice, cat.Id);
            SetPrivateProperty(prod, nameof(Product.Category), cat);

            var order = Order.Create(tableNumber, $"Mesa {tableNumber}", orderNumber: orderNumber);
            SetPrivateProperty(order, nameof(Order.CreatedAt), createdAtUtc);
            order.AddItem(prod.Id, qty, unitPrice, plateNumber: 1);

            var item = order.Items.First();
            SetPrivateProperty(item, nameof(OrderItem.Product), prod);

            return order;
        }

        private static void SetPrivateProperty<T>(object target, string propertyName, T value)
        {
            var prop = target.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!;
            prop.SetValue(target, value);
        }

        private sealed class InMemoryOrderRepo : IOrderRepository
        {
            private readonly List<Order> _orders;
            public InMemoryOrderRepo(params Order[] orders) => _orders = orders.ToList();

            public Task AddAsync(Order order, CancellationToken cancellationToken = default) { _orders.Add(order); return Task.CompletedTask; }
            public Task<Order?> GetActiveOrderByTableIdAsync(Guid tableId, CancellationToken cancellationToken = default) => Task.FromResult(_orders.FirstOrDefault(o => o.TableId == tableId));
            public Task<IEnumerable<Order>> GetAllActiveOrdersAsync(CancellationToken cancellationToken = default) => Task.FromResult<IEnumerable<Order>>(_orders.Where(o => o.Status is not OrderStatus.Delivered and not OrderStatus.Cancelled).ToList());
            public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_orders.FirstOrDefault(o => o.Id == id));
            public Task<int> GetNextOrderNumberAsync(CancellationToken cancellationToken = default) => Task.FromResult(1001);
            public Task<List<Order>> GetOrdersByDateRangeAsync(DateTime utcStart, DateTime utcEnd, CancellationToken cancellationToken = default) =>
                Task.FromResult(_orders.Where(o => o.CreatedAt >= utcStart && o.CreatedAt < utcEnd).OrderByDescending(o => o.CreatedAt).ToList());
            public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
            public Task UpdateAsync(Order order, CancellationToken cancellationToken = default) => Task.CompletedTask;
        }

        private sealed class RecordingNotifier : IOrderNotificationService
        {
            public List<(Guid OrderId, string NewStatus)> StatusEvents { get; } = new();
            public Task NotifyOrderCreatedAsync(Guid orderId, string tableNumber) => Task.CompletedTask;
            public Task NotifyOrderStatusChangedAsync(Guid orderId, string newStatus)
            {
                StatusEvents.Add((orderId, newStatus));
                return Task.CompletedTask;
            }
        }
    }
}
