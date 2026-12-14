using ComandasApp.Contracts.Orders;

namespace ComandasApp.Contracts.Analytics
{
    public class OrderHistoryDayDto
    {
        public DateOnly Date { get; set; }
        public int TotalOrders { get; set; }
        public int PaidOrders { get; set; }
        public int CancelledOrders { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal CashTotal { get; set; }
        public decimal CardTotal { get; set; }
        public decimal TransferTotal { get; set; }
        public List<OrderDto> Orders { get; set; } = new();
    }

    public class DailySalesPointDto
    {
        public DateOnly Date { get; set; }
        public string DayLabel { get; set; } = string.Empty;
        public decimal Revenue { get; set; }
        public int OrderCount { get; set; }
    }

    public class PaymentMethodBreakdownDto
    {
        public string Method { get; set; } = string.Empty;
        public string MethodLabel { get; set; } = string.Empty;
        public int OrderCount { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class StarDishDto
    {
        public string ProductName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public int UnitsSold { get; set; }
    }

    public class WeeklySalesStatsDto
    {
        public DateOnly WeekStart { get; set; }
        public DateOnly WeekEnd { get; set; }
        public int TotalOrders { get; set; }
        public decimal TotalRevenue { get; set; }
        public int PreviousWeekOrders { get; set; }
        public decimal PreviousWeekRevenue { get; set; }
        public decimal OrdersChangePercent { get; set; }
        public decimal RevenueChangePercent { get; set; }
        public string PeakHourWindow { get; set; } = "Sin datos";
        public string PeakStatusLabel { get; set; } = "Sin datos";
        public StarDishDto? StarDish { get; set; }
        public List<DailySalesPointDto> DailySeries { get; set; } = new();
        public List<PaymentMethodBreakdownDto> PaymentBreakdown { get; set; } = new();
    }
}
