namespace ComandasApp.Contracts.Orders
{
    public record KitchenDishSummaryItem(
        string CategoryName,
        string ProductName,
        int TotalQuantity);

    public static class KitchenBoardHelper
    {
        public const int DefaultDelayThresholdMinutes = 15;

        public static int GetElapsedMinutes(DateTime createdAt, DateTime? utcNow = null)
        {
            var reference = (utcNow ?? DateTime.UtcNow).ToUniversalTime();
            return Math.Max(0, (int)(reference - createdAt.ToUniversalTime()).TotalMinutes);
        }

        public static string NormalizeStatus(string? rawStatus) => (rawStatus ?? string.Empty).Trim().ToUpperInvariant() switch
        {
            "PENDING" or "NUEVO" or "PIDIENDO" => "PENDING",
            "PREPARING" or "PREPARANDO" or "ESPERA" => "PREPARING",
            "READY" or "LISTO" => "READY",
            "DELIVERED" or "ENTREGADO" => "DELIVERED",
            "CANCELLED" or "CANCELADO" => "CANCELLED",
            _ => (rawStatus ?? string.Empty).Trim().ToUpperInvariant()
        };

        public static bool IsDelayed(OrderDto order, int thresholdMinutes = DefaultDelayThresholdMinutes, DateTime? utcNow = null)
        {
            var status = NormalizeStatus(order.Status);
            if (status is not ("PENDING" or "PREPARING"))
                return false;

            return GetElapsedMinutes(order.CreatedAt, utcNow) >= thresholdMinutes;
        }

        public static string GetDisplayStatus(OrderDto order, int thresholdMinutes = DefaultDelayThresholdMinutes, DateTime? utcNow = null)
        {
            if (IsDelayed(order, thresholdMinutes, utcNow))
                return "Demora";

            return NormalizeStatus(order.Status) switch
            {
                "PENDING" => "Nuevo",
                "PREPARING" => "Preparando",
                "READY" => "Listo",
                "DELIVERED" => "Entregado",
                "CANCELLED" => "Cancelado",
                _ => order.Status
            };
        }

        public static List<OrderDto> SortOrders(
            IEnumerable<OrderDto> orders,
            string sortMode,
            int delayThresholdMinutes = DefaultDelayThresholdMinutes,
            DateTime? utcNow = null)
        {
            return sortMode switch
            {
                "priority" => orders
                    .OrderByDescending(o => IsDelayed(o, delayThresholdMinutes, utcNow))
                    .ThenBy(o => NormalizeStatus(o.Status) == "PENDING" ? 0 : 1)
                    .ThenBy(o => o.CreatedAt)
                    .ToList(),
                "newest" => orders
                    .OrderByDescending(o => o.CreatedAt)
                    .ToList(),
                _ => orders // "oldest" (FIFO cocina)
                    .OrderBy(o => o.CreatedAt)
                    .ToList()
            };
        }

        public static List<KitchenDishSummaryItem> BuildPrepSummary(IEnumerable<OrderDto> orders)
        {
            return orders
                .Where(o => NormalizeStatus(o.Status) is "PENDING" or "PREPARING")
                .SelectMany(o => o.Items)
                .GroupBy(i => new
                {
                    Category = string.IsNullOrWhiteSpace(i.CategoryName) ? "Otros" : i.CategoryName!.Trim(),
                    Product = i.ProductName.Trim()
                })
                .Select(g => new KitchenDishSummaryItem(
                    g.Key.Category,
                    g.Key.Product,
                    g.Sum(x => x.Quantity)))
                .OrderBy(x => GetCategorySortRank(x.CategoryName))
                .ThenByDescending(x => x.TotalQuantity)
                .ThenBy(x => x.ProductName)
                .ToList();
        }

        private static int GetCategorySortRank(string categoryName) => categoryName.ToLowerInvariant() switch
        {
            "entrada" => 1,
            "principio" => 2,
            "proteína" or "proteina" => 3,
            "bebida" => 4,
            "adicional" => 5,
            _ => 99
        };
    }
}
