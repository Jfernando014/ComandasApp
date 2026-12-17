using System.Globalization;
using System.Text;

namespace ComandasApp.Contracts.Analytics
{
    public static class DailyCloseFormatter
    {
        private static readonly CultureInfo EsCoCulture = new("es-CO");

        public static string FormatWhatsAppSummary(OrderHistoryDayDto day)
        {
            var sb = new StringBuilder();
            var formattedDate = day.Date.ToString("dddd d 'de' MMMM yyyy", EsCoCulture);
            if (!string.IsNullOrEmpty(formattedDate))
                formattedDate = char.ToUpper(formattedDate[0], EsCoCulture) + formattedDate[1..];

            sb.AppendLine($"📊 *Cierre de Caja — ComandasApp*");
            sb.AppendLine($"📅 {formattedDate}");
            sb.AppendLine();
            sb.AppendLine($"🧾 *Pedidos válidos:* {day.TotalOrders}");
            sb.AppendLine($"✅ *Cobrados:* {day.PaidOrders}");
            if (day.CancelledOrders > 0)
                sb.AppendLine($"❌ *Cancelados:* {day.CancelledOrders}");

            sb.AppendLine($"💰 *Recaudo total:* {FormatCop(day.TotalRevenue)}");
            sb.AppendLine();
            sb.AppendLine("💳 *Desglose por método:*");
            sb.AppendLine($"• Efectivo: {FormatCop(day.CashTotal)}");
            sb.AppendLine($"• Tarjeta: {FormatCop(day.CardTotal)}");
            sb.AppendLine($"• Transferencia: {FormatCop(day.TransferTotal)}");

            var topDishes = day.Orders
                .Where(o => !string.Equals(o.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
                .SelectMany(o => o.Items)
                .GroupBy(i => i.ProductName.Trim())
                .Select(g => new { Name = g.Key, Units = g.Sum(x => x.Quantity) })
                .OrderByDescending(x => x.Units)
                .ThenBy(x => x.Name)
                .Take(3)
                .ToList();

            if (topDishes.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("⭐ *Top platos del día:*");
                foreach (var dish in topDishes)
                {
                    sb.AppendLine($"• {dish.Name}: {dish.Units} uds");
                }
            }

            return sb.ToString().TrimEnd();
        }

        public static string FormatCsv(OrderHistoryDayDto day)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Fecha,Consecutivo,Mesa,Hora,Estado,Comensales,Pagado,MetodoPago,Referencia,Total");

            foreach (var order in day.Orders)
            {
                var orderNum = order.OrderNumber > 0 ? $"#{order.OrderNumber}" : order.Id.ToString()[..6];
                var hora = order.CreatedAt.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture);
                var pagado = order.IsPaid ? "Si" : "No";
                var metodo = order.Payment?.MethodLabel ?? string.Empty;
                var referencia = order.Payment?.Reference ?? string.Empty;
                var total = order.TotalAmount.ToString("0.##", CultureInfo.InvariantCulture);

                sb.AppendLine(string.Join(",",
                    day.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    EscapeCsv(orderNum),
                    EscapeCsv($"Mesa {order.TableNumber}"),
                    hora,
                    EscapeCsv(order.Status),
                    order.GuestCount.ToString(CultureInfo.InvariantCulture),
                    pagado,
                    EscapeCsv(metodo),
                    EscapeCsv(referencia),
                    total));
            }

            return sb.ToString();
        }

        private static string EscapeCsv(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
                return "\"" + value.Replace("\"", "\"\"") + "\"";

            return value;
        }

        private static string FormatCop(decimal amount)
        {
            var rounded = Math.Round(amount, 0, MidpointRounding.AwayFromZero);
            return "$" + rounded.ToString("N0", EsCoCulture);
        }
    }
}
