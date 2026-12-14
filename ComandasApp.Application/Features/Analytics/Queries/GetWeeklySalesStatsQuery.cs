using System.Globalization;
using ComandasApp.Application.Common;
using ComandasApp.Application.Features.Orders.Services;
using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Contracts.Analytics;
using ComandasApp.Domain.Entities;
using MediatR;

namespace ComandasApp.Application.Features.Analytics.Queries
{
    public record GetWeeklySalesStatsQuery(DateOnly? ReferenceDate = null) : IRequest<WeeklySalesStatsDto>;

    public class GetWeeklySalesStatsQueryHandler : IRequestHandler<GetWeeklySalesStatsQuery, WeeklySalesStatsDto>
    {
        private static readonly string[] DayLabels = ["Lun", "Mar", "Mié", "Jue", "Vie", "Sáb", "Dom"];

        private readonly IOrderRepository _orderRepository;

        public GetWeeklySalesStatsQueryHandler(IOrderRepository orderRepository)
        {
            _orderRepository = orderRepository;
        }

        public async Task<WeeklySalesStatsDto> Handle(GetWeeklySalesStatsQuery request, CancellationToken cancellationToken)
        {
            var referenceDate = request.ReferenceDate ?? RestaurantClock.Today();
            var weekStart = RestaurantClock.GetWeekStart(referenceDate);
            var weekEnd = weekStart.AddDays(6);
            var prevWeekStart = weekStart.AddDays(-7);

            var (fullUtcStart, fullUtcEnd) = RestaurantClock.GetUtcRangeForDateSpan(prevWeekStart, weekEnd);
            var (currentWeekUtcStart, _) = RestaurantClock.GetUtcRangeForDateSpan(weekStart, weekEnd);

            var allOrders = await _orderRepository.GetOrdersByDateRangeAsync(fullUtcStart, fullUtcEnd, cancellationToken);
            var validOrders = allOrders.Where(o => o.Status != OrderStatus.Cancelled).ToList();

            var currentWeekOrders = validOrders.Where(o => o.CreatedAt >= currentWeekUtcStart).ToList();
            var previousWeekOrders = validOrders.Where(o => o.CreatedAt < currentWeekUtcStart).ToList();

            var totalOrders = currentWeekOrders.Count;
            var totalRevenue = currentWeekOrders.Sum(o => o.GetTotalAmount());
            var prevOrders = previousWeekOrders.Count;
            var prevRevenue = previousWeekOrders.Sum(o => o.GetTotalAmount());

            // Serie diaria Lun - Dom
            var dailySeries = new List<DailySalesPointDto>(7);
            for (var i = 0; i < 7; i++)
            {
                var dayDate = weekStart.AddDays(i);
                var dayOrders = currentWeekOrders
                    .Where(o => DateOnly.FromDateTime(RestaurantClock.ToLocalDateTime(o.CreatedAt)) == dayDate)
                    .ToList();

                dailySeries.Add(new DailySalesPointDto
                {
                    Date = dayDate,
                    DayLabel = DayLabels[i],
                    Revenue = dayOrders.Sum(o => o.GetTotalAmount()),
                    OrderCount = dayOrders.Count
                });
            }

            // Hora pico en hora local Colombia
            var (peakWindow, peakStatus) = CalculatePeakHour(currentWeekOrders);

            // Plato estrella (prioriza Proteína o Entrada si hay empate, o el más vendido)
            var starDish = CalculateStarDish(currentWeekOrders);

            // Desglose por método de pago
            var paidCurrent = currentWeekOrders.Where(o => o.Payment != null).ToList();
            var paymentBreakdown = Enum.GetValues<PaymentMethod>()
                .Select(method =>
                {
                    var matching = paidCurrent.Where(o => o.Payment!.Method == method).ToList();
                    return new PaymentMethodBreakdownDto
                    {
                        Method = method.ToString(),
                        MethodLabel = OrderMapper.GetPaymentMethodLabel(method),
                        OrderCount = matching.Count,
                        TotalAmount = matching.Sum(o => o.Payment!.Amount)
                    };
                })
                .ToList();

            return new WeeklySalesStatsDto
            {
                WeekStart = weekStart,
                WeekEnd = weekEnd,
                TotalOrders = totalOrders,
                TotalRevenue = totalRevenue,
                PreviousWeekOrders = prevOrders,
                PreviousWeekRevenue = prevRevenue,
                OrdersChangePercent = CalculatePercentChange(prevOrders, totalOrders),
                RevenueChangePercent = CalculatePercentChange(prevRevenue, totalRevenue),
                PeakHourWindow = peakWindow,
                PeakStatusLabel = peakStatus,
                StarDish = starDish,
                DailySeries = dailySeries,
                PaymentBreakdown = paymentBreakdown
            };
        }

        private static decimal CalculatePercentChange(decimal previous, decimal current)
        {
            if (previous == 0m)
                return current > 0m ? 100m : 0m;

            return Math.Round(((current - previous) / previous) * 100m, 1);
        }

        private static (string Window, string StatusLabel) CalculatePeakHour(List<Order> orders)
        {
            if (orders.Count == 0)
                return ("Sin datos", "Sin datos");

            var topBucket = orders
                .GroupBy(o => RestaurantClock.ToLocalDateTime(o.CreatedAt).Hour)
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Key)
                .First();

            var startTime = new TimeOnly(topBucket.Key, 0);
            var endTime = startTime.AddHours(1);

            var window = $"{FormatHour(startTime)} - {FormatHour(endTime)}";
            var status = topBucket.Count() >= 8 ? "Alta demanda" : "Estable";
            return (window, status);
        }

        private static string FormatHour(TimeOnly time)
        {
            return time.ToString("h:mm tt", CultureInfo.InvariantCulture).ToLowerInvariant();
        }

        private static StarDishDto? CalculateStarDish(List<Order> orders)
        {
            var items = orders.SelectMany(o => o.Items).ToList();
            if (items.Count == 0)
                return null;

            var grouped = items
                .GroupBy(i => new
                {
                    ProductName = i.Product?.Name ?? "Producto",
                    CategoryName = i.Product?.Category?.Name ?? "Menú del Día"
                })
                .Select(g => new
                {
                    g.Key.ProductName,
                    g.Key.CategoryName,
                    Units = g.Sum(x => x.Quantity),
                    Priority = GetCategoryPriority(g.Key.CategoryName)
                })
                .OrderByDescending(x => x.Units)
                .ThenBy(x => x.Priority)
                .ThenBy(x => x.ProductName)
                .First();

            return new StarDishDto
            {
                ProductName = grouped.ProductName,
                CategoryName = grouped.CategoryName,
                UnitsSold = grouped.Units
            };
        }

        private static int GetCategoryPriority(string categoryName) => categoryName.ToLowerInvariant() switch
        {
            "proteína" or "proteina" => 1,
            "entrada" => 2,
            "principio" => 3,
            _ => 4
        };
    }
}
