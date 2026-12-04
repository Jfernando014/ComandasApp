using System.Globalization;
using System.Text;
using ComandasApp.Contracts.Menu;

namespace ComandasApp.Application.Features.DailyMenus.Services
{
    public static class WhatsAppMenuFormatter
    {
        private static readonly CultureInfo EsCoCulture = new("es-CO");

        public static WhatsAppMenuMessageDto Format(DailyMenuDto menu)
        {
            var sb = new StringBuilder();
            var formattedDate = FormatSpanishDate(menu.Date);

            sb.AppendLine($"🍽️ *{menu.Title}* — {formattedDate}");
            if (menu.BasePrice > 0)
            {
                sb.AppendLine($"💰 *Precio:* {FormatCop(menu.BasePrice)}");
            }

            var availableCount = 0;

            foreach (var section in menu.Sections.OrderBy(s => s.DisplayOrder))
            {
                var availableItems = section.Items.Where(i => i.IsAvailable).ToList();
                if (availableItems.Count == 0)
                    continue;

                sb.AppendLine();
                sb.AppendLine($"{GetCategoryEmoji(section.CategoryName)} *{section.CategoryName}:*");

                foreach (var item in availableItems)
                {
                    availableCount++;
                    if (item.ExtraPrice > 0)
                    {
                        var priceTag = section.UsesDailyBasePrice
                            ? $" (+{FormatCop(item.ExtraPrice)})"
                            : $" ({FormatCop(item.ExtraPrice)})";
                        sb.AppendLine($"• {item.ProductName}{priceTag}");
                    }
                    else
                    {
                        sb.AppendLine($"• {item.ProductName}");
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(menu.Notes))
            {
                sb.AppendLine();
                sb.AppendLine($"📝 _{menu.Notes}_");
            }

            return new WhatsAppMenuMessageDto
            {
                Date = menu.Date,
                Message = sb.ToString().TrimEnd(),
                AvailableItemsCount = availableCount
            };
        }

        private static string FormatSpanishDate(DateOnly date)
        {
            var text = date.ToString("dddd d 'de' MMMM", EsCoCulture);
            return string.IsNullOrEmpty(text)
                ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : char.ToUpper(text[0], EsCoCulture) + text[1..];
        }

        private static string FormatCop(decimal amount)
        {
            var rounded = Math.Round(amount, 0, MidpointRounding.AwayFromZero);
            return "$" + rounded.ToString("N0", EsCoCulture);
        }

        private static string GetCategoryEmoji(string categoryName)
        {
            return WhatsAppMenuParser.NormalizeText(categoryName) switch
            {
                "entrada" => "🍲",
                "principio" => "🥘",
                "proteina" => "🍗",
                "bebida" => "🥤",
                "adicional" => "✨",
                _ => "🍴"
            };
        }
    }
}
