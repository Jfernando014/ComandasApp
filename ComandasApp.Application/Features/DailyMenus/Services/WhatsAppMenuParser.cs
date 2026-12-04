using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ComandasApp.Domain.Common.Exceptions;

namespace ComandasApp.Application.Features.DailyMenus.Services
{
    public record ParsedMenuDish(string Name, decimal ExtraPrice, decimal? ExplicitFullPrice, string SuggestedIcon);

    public record ParsedMenuSection(string CategoryName, List<ParsedMenuDish> Dishes);

    public record ParsedWhatsAppMenu(
        string? Title,
        decimal? BasePrice,
        string? Notes,
        List<ParsedMenuSection> Sections,
        List<string> Warnings);

    public static partial class WhatsAppMenuParser
    {
        private static readonly Dictionary<string, string> CategoryAliases = new(StringComparer.OrdinalIgnoreCase)
        {
            ["entrada"] = "Entrada",
            ["entradas"] = "Entrada",
            ["sopa"] = "Entrada",
            ["sopas"] = "Entrada",
            ["caldo"] = "Entrada",
            ["caldos"] = "Entrada",

            ["principio"] = "Principio",
            ["principios"] = "Principio",
            ["acompanamiento"] = "Principio",
            ["acompanamientos"] = "Principio",
            ["guarnicion"] = "Principio",
            ["guarniciones"] = "Principio",

            ["proteina"] = "Proteína",
            ["proteinas"] = "Proteína",
            ["carne"] = "Proteína",
            ["carnes"] = "Proteína",
            ["plato fuerte"] = "Proteína",
            ["platos fuertes"] = "Proteína",
            ["seco"] = "Proteína",
            ["secos"] = "Proteína",
            ["fuerte"] = "Proteína",

            ["bebida"] = "Bebida",
            ["bebidas"] = "Bebida",
            ["jugo"] = "Bebida",
            ["jugos"] = "Bebida",
            ["sobremesa"] = "Bebida",
            ["sobremesas"] = "Bebida",
            ["refresco"] = "Bebida",
            ["refrescos"] = "Bebida",

            ["adicional"] = "Adicional",
            ["adicionales"] = "Adicional",
            ["extra"] = "Adicional",
            ["extras"] = "Adicional",
            ["postre"] = "Adicional",
            ["postres"] = "Adicional"
        };

        private static readonly string[] NotePrefixes =
        [
            "incluye",
            "nota",
            "notas",
            "observacion",
            "observaciones",
            "aviso",
            "horario"
        ];

        private static readonly string[] PriceKeywords =
        [
            "precio",
            "valor",
            "costo",
            "tarifa"
        ];

        public static ParsedWhatsAppMenu Parse(string rawText)
        {
            if (string.IsNullOrWhiteSpace(rawText))
                throw new DomainException("El texto del menú de WhatsApp no puede estar vacío.");

            string? title = null;
            decimal? basePrice = null;
            var notesList = new List<string>();
            var warnings = new List<string>();
            var sectionsMap = new Dictionary<string, List<ParsedMenuDish>>(StringComparer.OrdinalIgnoreCase);
            var sectionOrder = new List<string>();
            string? currentCategory = null;

            var lines = rawText
                .Replace("\r\n", "\n")
                .Replace("\r", "\n")
                .Split('\n', StringSplitOptions.RemoveEmptyEntries);

            foreach (var rawLine in lines)
            {
                var line = CleanFormatting(rawLine);
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                // 1. Verificar si la línea es una nota ("Incluye: ...", "Nota: ...")
                if (TryExtractNote(line, out var noteText))
                {
                    notesList.Add(noteText);
                    currentCategory = null;
                    continue;
                }

                // 2. Verificar si la línea es encabezado de categoría (con o sin platos en la misma línea)
                if (TryExtractCategoryHeader(line, out var categoryName, out var inlineContent))
                {
                    currentCategory = categoryName;
                    if (!sectionsMap.ContainsKey(categoryName))
                    {
                        sectionsMap[categoryName] = new List<ParsedMenuDish>();
                        sectionOrder.Add(categoryName);
                    }

                    if (!string.IsNullOrWhiteSpace(inlineContent))
                    {
                        AddDishesFromLine(sectionsMap[categoryName], inlineContent, categoryName);
                    }

                    continue;
                }

                // 3. Verificar si la línea define el precio base del menú del día (fuera de una categoría o con palabra clave de precio)
                if (TryExtractBasePriceLine(line, currentCategory == null, out var detectedPrice, out var remainingTitle))
                {
                    basePrice ??= detectedPrice;
                    if (title == null && !string.IsNullOrWhiteSpace(remainingTitle))
                    {
                        title = remainingTitle;
                    }
                    continue;
                }

                // 4. Si aún no hemos entrado a ninguna categoría, puede ser el título del menú (ej. "Menú del Día")
                if (currentCategory == null)
                {
                    if (title == null && line.Length <= 80)
                    {
                        title = line;
                    }
                    else
                    {
                        warnings.Add($"Línea ignorada fuera de categoría: '{line}'");
                    }
                    continue;
                }

                // 5. Línea de platos perteneciente a la categoría activa
                AddDishesFromLine(sectionsMap[currentCategory], line, currentCategory);
            }

            var sections = sectionOrder
                .Where(cat => sectionsMap[cat].Count > 0)
                .Select(cat => new ParsedMenuSection(cat, sectionsMap[cat]))
                .ToList();

            if (sections.Count == 0)
            {
                throw new DomainException(
                    "No se pudieron identificar secciones ni platos en el mensaje. Usa encabezados como 'Entrada:', 'Principio:', 'Proteína:' o 'Bebida:'.");
            }

            if (basePrice == null)
            {
                warnings.Add("No se detectó un precio base en el texto; se usará el precio configurado o el anterior.");
            }

            var combinedNotes = notesList.Count > 0 ? string.Join(" | ", notesList) : null;

            return new ParsedWhatsAppMenu(title, basePrice, combinedNotes, sections, warnings);
        }

        private static bool TryExtractNote(string line, out string noteText)
        {
            var normalized = NormalizeText(line);
            foreach (var prefix in NotePrefixes)
            {
                if (normalized.StartsWith(prefix + ":", StringComparison.Ordinal) ||
                    normalized.StartsWith(prefix + " ", StringComparison.Ordinal))
                {
                    noteText = line.Trim();
                    return true;
                }
            }

            noteText = string.Empty;
            return false;
        }

        private static bool TryExtractCategoryHeader(string line, out string canonicalCategory, out string inlineContent)
        {
            canonicalCategory = string.Empty;
            inlineContent = string.Empty;

            var colonIndex = line.IndexOf(':');
            if (colonIndex > 0)
            {
                var left = line[..colonIndex].Trim();
                var normalizedLeft = NormalizeText(left);

                if (CategoryAliases.TryGetValue(normalizedLeft, out var mapped))
                {
                    canonicalCategory = mapped;
                    inlineContent = line[(colonIndex + 1)..].Trim();
                    return true;
                }
            }

            // Encabezado sin dos puntos (ej. "ENTRADA", "PROTEÍNA")
            var normalizedFull = NormalizeText(line.TrimEnd(':'));
            if (CategoryAliases.TryGetValue(normalizedFull, out var mappedStandalone))
            {
                canonicalCategory = mappedStandalone;
                inlineContent = string.Empty;
                return true;
            }

            return false;
        }

        private static bool TryExtractBasePriceLine(string line, bool allowHeaderPrice, out decimal price, out string? titleCandidate)
        {
            price = 0;
            titleCandidate = null;

            var normalized = NormalizeText(line);
            var hasPriceKeyword = PriceKeywords.Any(k => normalized.Contains(k, StringComparison.Ordinal));
            var hasCurrencySymbol = line.Contains('$');

            if (!hasPriceKeyword && !(allowHeaderPrice && hasCurrencySymbol))
                return false;

            var match = PricePattern().Match(line);
            if (!match.Success)
                return false;

            if (!TryParseMoney(match.Groups["amount"].Value, out price))
                return false;

            if (!hasPriceKeyword && allowHeaderPrice)
            {
                var withoutPrice = PricePattern().Replace(line, string.Empty).Trim(' ', '-', ':', '|', '•');
                if (!string.IsNullOrWhiteSpace(withoutPrice))
                    titleCandidate = withoutPrice;
            }

            return true;
        }

        private static void AddDishesFromLine(List<ParsedMenuDish> target, string rawItemsLine, string categoryName)
        {
            var segments = SplitDishes(rawItemsLine);

            foreach (var rawSegment in segments)
            {
                var segment = CleanFormatting(rawSegment);
                if (string.IsNullOrWhiteSpace(segment))
                    continue;

                var (dishName, extraPrice, explicitFullPrice) = ExtractDishPrice(segment);
                dishName = dishName.Trim(' ', '-', ':', '.', ',', ';', '•');

                if (string.IsNullOrWhiteSpace(dishName))
                    continue;

                // Evitar duplicados dentro de la misma categoría
                if (target.Any(d => string.Equals(NormalizeText(d.Name), NormalizeText(dishName), StringComparison.Ordinal)))
                    continue;

                var icon = SuggestIcon(dishName, categoryName);
                target.Add(new ParsedMenuDish(dishName, extraPrice, explicitFullPrice, icon));
            }
        }

        private static IEnumerable<string> SplitDishes(string line)
        {
            // Separar por comas, barras, punto y coma o pipe
            var primarySplits = DishSeparatorPattern().Split(line);
            foreach (var part in primarySplits)
            {
                if (!string.IsNullOrWhiteSpace(part))
                    yield return part;
            }
        }

        private static (string Name, decimal ExtraPrice, decimal? ExplicitFullPrice) ExtractDishPrice(string dishText)
        {
            // Caso 1: Recargo explícito tipo "(+$3.000)", "+$3.000", "(+3.000)", "+3000"
            var extraMatch = ExtraPricePattern().Match(dishText);
            if (extraMatch.Success && TryParseMoney(extraMatch.Groups["amount"].Value, out var extra))
            {
                var cleanName = ExtraPricePattern().Replace(dishText, string.Empty).Trim();
                return (cleanName, extra, null);
            }

            // Caso 2: Precio explícito tipo "($18.000)" o "$18.000"
            var explicitMatch = DishExplicitPricePattern().Match(dishText);
            if (explicitMatch.Success && TryParseMoney(explicitMatch.Groups["amount"].Value, out var fullPrice))
            {
                var cleanName = DishExplicitPricePattern().Replace(dishText, string.Empty).Trim();
                return (cleanName, 0m, fullPrice);
            }

            return (dishText, 0m, null);
        }

        public static bool TryParseMoney(string rawAmount, out decimal value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(rawAmount))
                return false;

            var cleaned = rawAmount.Trim().Replace(" ", string.Empty);

            // Formato colombiano con separador de miles: 15.000 o 1.250.000 o 15,000
            if (ThousandsPattern().IsMatch(cleaned))
            {
                var digitsOnly = cleaned.Replace(".", string.Empty).Replace(",", string.Empty);
                return decimal.TryParse(digitsOnly, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
            }

            // Formato decimal estándar (ej. 15.50 o 15,50)
            var normalizedDecimal = cleaned.Replace(',', '.');
            return decimal.TryParse(normalizedDecimal, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
        }

        public static string SuggestIcon(string dishName, string categoryName)
        {
            var n = NormalizeText(dishName);

            if (n.Contains("sopa") || n.Contains("sancocho") || n.Contains("crema") || n.Contains("caldo") || n.Contains("ajiaco") || n.Contains("consome"))
                return "soup_kitchen";

            if (n.Contains("fruta") || n.Contains("ensalada") || n.Contains("aguacate") || n.Contains("verdura"))
                return "nutrition";

            if (n.Contains("frijol") || n.Contains("lenteja") || n.Contains("garbanzo") || n.Contains("arveja") || n.Contains("grano"))
                return "grain";

            if (n.Contains("fideo") || n.Contains("pasta") || n.Contains("espagueti") || n.Contains("tallarin"))
                return "ramen_dining";

            if (n.Contains("pollo") || n.Contains("pechuga") || n.Contains("huevo") || n.Contains("gallina"))
                return "egg_alt";

            if (n.Contains("carne") || n.Contains("res") || n.Contains("cerdo") || n.Contains("chuleta") || n.Contains("churrasco") || n.Contains("lomo") || n.Contains("costilla") || n.Contains("higado") || n.Contains("sobrebarriga"))
                return "kebab_dining";

            if (n.Contains("pescado") || n.Contains("trucha") || n.Contains("mojarra") || n.Contains("bagre") || n.Contains("tilapia") || n.Contains("atun"))
                return "set_meal";

            if (n.Contains("jugo") || n.Contains("limonada") || n.Contains("mora") || n.Contains("lulo") || n.Contains("maracuya") || n.Contains("mango") || n.Contains("guayaba") || n.Contains("agua") || n.Contains("gaseosa") || n.Contains("claro") || n.Contains("panela"))
                return "local_bar";

            return NormalizeText(categoryName) switch
            {
                "entrada" => "restaurant",
                "principio" => "skillet",
                "proteina" => "set_meal",
                "bebida" => "local_bar",
                _ => "restaurant_menu"
            };
        }

        private static string CleanFormatting(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            // Quitar marcadores de formato WhatsApp (*negrita*, _cursiva_, ~tachado~)
            var withoutMarkdown = input
                .Replace("*", string.Empty)
                .Replace("_", string.Empty)
                .Replace("~", string.Empty)
                .Replace("`", string.Empty)
                .Trim();

            // Quitar emojis y viñetas al inicio de la línea manteniendo letras, números y signo $
            var sb = new StringBuilder(withoutMarkdown.Length);
            var started = false;
            foreach (var rune in withoutMarkdown.EnumerateRunes())
            {
                if (!started)
                {
                    if (Rune.IsLetterOrDigit(rune) || rune.Value == '$')
                    {
                        started = true;
                        sb.Append(rune);
                    }
                    continue;
                }

                // Dentro de la línea conservar texto legible, puntuación básica y símbolos de moneda
                var cat = Rune.GetUnicodeCategory(rune);
                if (cat != UnicodeCategory.OtherSymbol && cat != UnicodeCategory.Format && cat != UnicodeCategory.Surrogate)
                {
                    sb.Append(rune);
                }
            }

            return MultiSpacePattern().Replace(sb.ToString(), " ").Trim();
        }

        public static string NormalizeText(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            var decomposed = text.Trim().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            foreach (var c in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }

            return MultiSpacePattern()
                .Replace(sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant(), " ")
                .Trim();
        }

        [GeneratedRegex(@"\$?\s*(?<amount>\d{1,3}(?:[.,]\d{3})+|\d+(?:[.,]\d{1,2})?)")]
        private static partial Regex PricePattern();

        [GeneratedRegex(@"\(?\s*\+\s*\$?\s*(?<amount>\d{1,3}(?:[.,]\d{3})+|\d+(?:[.,]\d{1,2})?)\s*\)?")]
        private static partial Regex ExtraPricePattern();

        [GeneratedRegex(@"\(?\s*\$\s*(?<amount>\d{1,3}(?:[.,]\d{3})+|\d+(?:[.,]\d{1,2})?)\s*\)?")]
        private static partial Regex DishExplicitPricePattern();

        [GeneratedRegex(@"^\d{1,3}([.,]\d{3})+$")]
        private static partial Regex ThousandsPattern();

        [GeneratedRegex(@"\s*[,;/|]\s*")]
        private static partial Regex DishSeparatorPattern();

        [GeneratedRegex(@"\s{2,}")]
        private static partial Regex MultiSpacePattern();
    }
}
