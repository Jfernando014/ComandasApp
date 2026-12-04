using ComandasApp.Application.Features.DailyMenus.Services;
using ComandasApp.Contracts.Menu;
using ComandasApp.Domain.Common.Exceptions;

namespace ComandasApp.Test.Application
{
    public class WhatsAppMenuParserTests
    {
        [Fact]
        public void Parse_StandardColombianWhatsAppMessage_ExtractsAllSectionsPriceAndNotes()
        {
            var message = """
                🍽️ *Menú del Día*
                💰 Precio: $15.000

                🍲 *Entrada:* Sancocho de Guineo, Fruta
                🥘 *Principio:* Frijol, Fideos, Lentejas
                🍗 *Proteína:*
                - Carne de Res
                - Pollo sudado
                - Chuleta de cerdo (+$3.000)
                🥤 *Bebida:* Jugo de lulo / Limonada

                📝 Incluye arroz, ensalada y sobremesa
                """;

            var parsed = WhatsAppMenuParser.Parse(message);

            Assert.Equal("Menú del Día", parsed.Title);
            Assert.Equal(15000m, parsed.BasePrice);
            Assert.Contains("Incluye arroz", parsed.Notes);
            Assert.Equal(4, parsed.Sections.Count);

            var entrada = parsed.Sections.Single(s => s.CategoryName == "Entrada");
            Assert.Equal(2, entrada.Dishes.Count);
            Assert.Equal("soup_kitchen", entrada.Dishes[0].SuggestedIcon);
            Assert.Equal("nutrition", entrada.Dishes[1].SuggestedIcon);

            var proteina = parsed.Sections.Single(s => s.CategoryName == "Proteína");
            Assert.Equal(3, proteina.Dishes.Count);
            var chuleta = proteina.Dishes.Single(d => d.Name == "Chuleta de cerdo");
            Assert.Equal(3000m, chuleta.ExtraPrice);

            var bebida = parsed.Sections.Single(s => s.CategoryName == "Bebida");
            Assert.Equal(2, bebida.Dishes.Count);
            Assert.Empty(parsed.Warnings);
        }

        [Fact]
        public void Parse_UppercaseNoColonFormatWithHeaderPrice_ExtractsCorrectly()
        {
            var message = """
                *ALMUERZO DE HOY $14.000*
                ENTRADA
                • Crema de ahuyama
                PRINCIPIO
                • Frijoles
                • Frijoles
                PROTEINA
                • Trucha ($18.000)
                • Pechuga a la plancha (+2.000)
                JUGO
                • Mora
                """;

            var parsed = WhatsAppMenuParser.Parse(message);

            Assert.Equal(14000m, parsed.BasePrice);
            Assert.Equal("ALMUERZO DE HOY", parsed.Title);

            var principio = parsed.Sections.Single(s => s.CategoryName == "Principio");
            Assert.Single(principio.Dishes); // Deduplicado

            var proteina = parsed.Sections.Single(s => s.CategoryName == "Proteína");
            var trucha = proteina.Dishes.Single(d => d.Name == "Trucha");
            Assert.Equal(18000m, trucha.ExplicitFullPrice);

            var pechuga = proteina.Dishes.Single(d => d.Name == "Pechuga a la plancha");
            Assert.Equal(2000m, pechuga.ExtraPrice);
        }

        [Fact]
        public void Parse_MissingBasePrice_AddsWarningButStillParsesSections()
        {
            var message = """
                Entrada: Sopa, Fruta
                Proteína: Carne asada
                """;

            var parsed = WhatsAppMenuParser.Parse(message);

            Assert.Null(parsed.BasePrice);
            Assert.Equal(2, parsed.Sections.Count);
            Assert.Single(parsed.Warnings);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("Hola buenas tardes, ya abrimos")]
        public void Parse_EmptyOrUnstructuredMessage_ThrowsDomainException(string invalidMessage)
        {
            Assert.Throws<DomainException>(() => WhatsAppMenuParser.Parse(invalidMessage));
        }

        [Theory]
        [InlineData("15.000", 15000)]
        [InlineData("15,000", 15000)]
        [InlineData("1.250.000", 1250000)]
        [InlineData("15000", 15000)]
        [InlineData("15.50", 15.50)]
        public void TryParseMoney_HandlesColombianAndDecimalFormats(string raw, decimal expected)
        {
            var ok = WhatsAppMenuParser.TryParseMoney(raw, out var value);

            Assert.True(ok);
            Assert.Equal(expected, value);
        }

        [Fact]
        public void Formatter_ExcludesSoldOutItemsAndIncludesSurcharges()
        {
            var dto = new DailyMenuDto
            {
                Date = new DateOnly(2026, 12, 3),
                Title = "Menú del Día",
                BasePrice = 15000m,
                Notes = "Incluye arroz y ensalada",
                Sections =
                [
                    new DailyMenuSectionDto
                    {
                        CategoryName = "Entrada",
                        DisplayOrder = 1,
                        UsesDailyBasePrice = false,
                        Items =
                        [
                            new DailyMenuItemDto { ProductName = "Sopa", IsAvailable = true },
                            new DailyMenuItemDto { ProductName = "Fruta", IsAvailable = false }
                        ]
                    },
                    new DailyMenuSectionDto
                    {
                        CategoryName = "Proteína",
                        DisplayOrder = 3,
                        UsesDailyBasePrice = true,
                        Items =
                        [
                            new DailyMenuItemDto { ProductName = "Carne de Res", ExtraPrice = 0m, EffectivePrice = 15000m, IsAvailable = true },
                            new DailyMenuItemDto { ProductName = "Churrasco", ExtraPrice = 3000m, EffectivePrice = 18000m, IsAvailable = true }
                        ]
                    }
                ]
            };

            var formatted = WhatsAppMenuFormatter.Format(dto);

            Assert.Equal(3, formatted.AvailableItemsCount);
            Assert.Contains("Sopa", formatted.Message);
            Assert.DoesNotContain("Fruta", formatted.Message);
            Assert.Contains("Churrasco (+$3", formatted.Message);
            Assert.Contains("Incluye arroz y ensalada", formatted.Message);
        }
    }
}
