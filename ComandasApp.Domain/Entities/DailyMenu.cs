using ComandasApp.Domain.Common.Exceptions;

namespace ComandasApp.Domain.Entities
{
    public class DailyMenu
    {
        public Guid Id { get; private set; }
        public DateOnly Date { get; private set; }
        public string Title { get; private set; } = "Menú del Día";
        public decimal BasePrice { get; private set; }
        public string? Notes { get; private set; }
        public string? SourceText { get; private set; }
        public bool IsPublished { get; private set; }
        public DateTime UpdatedAt { get; private set; }

        private readonly List<DailyMenuItem> _items = new();
        public IReadOnlyCollection<DailyMenuItem> Items => _items.AsReadOnly();

        private DailyMenu() { } // Para EF Core

        private DailyMenu(DateOnly date, decimal basePrice, string title, string? notes, string? sourceText)
        {
            Id = Guid.NewGuid();
            Date = date;
            BasePrice = basePrice;
            Title = title;
            Notes = notes;
            SourceText = sourceText;
            IsPublished = true;
            UpdatedAt = DateTime.UtcNow;
        }

        public static DailyMenu Create(
            DateOnly date,
            decimal basePrice,
            string? title = null,
            string? notes = null,
            string? sourceText = null)
        {
            if (basePrice < 0)
                throw new DomainException("El precio base del menú del día no puede ser negativo.");

            var normalizedTitle = string.IsNullOrWhiteSpace(title) ? "Menú del Día" : title.Trim();
            var normalizedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

            return new DailyMenu(date, basePrice, normalizedTitle, normalizedNotes, sourceText);
        }

        public void UpdateDetails(decimal basePrice, string? title = null, string? notes = null, string? sourceText = null)
        {
            if (basePrice < 0)
                throw new DomainException("El precio base del menú del día no puede ser negativo.");

            BasePrice = basePrice;

            if (!string.IsNullOrWhiteSpace(title))
                Title = title.Trim();

            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

            if (sourceText != null)
                SourceText = sourceText;

            UpdatedAt = DateTime.UtcNow;
        }

        public void AddItem(Guid productId, bool isAvailable = true)
        {
            if (productId == Guid.Empty)
                throw new DomainException("El identificador del producto no es válido.");

            var existing = _items.FirstOrDefault(i => i.ProductId == productId);
            if (existing != null)
            {
                existing.SetAvailability(isAvailable);
            }
            else
            {
                _items.Add(new DailyMenuItem(Id, productId, isAvailable));
            }

            UpdatedAt = DateTime.UtcNow;
        }

        public void ReplaceItems(IEnumerable<Guid> productIds)
        {
            var uniqueIds = productIds.Where(id => id != Guid.Empty).Distinct().ToHashSet();

            _items.RemoveAll(i => !uniqueIds.Contains(i.ProductId));

            foreach (var productId in uniqueIds)
            {
                var existing = _items.FirstOrDefault(i => i.ProductId == productId);
                if (existing != null)
                {
                    existing.SetAvailability(true);
                }
                else
                {
                    _items.Add(new DailyMenuItem(Id, productId, true));
                }
            }

            UpdatedAt = DateTime.UtcNow;
        }

        public void RemoveItem(Guid productId)
        {
            var removed = _items.RemoveAll(i => i.ProductId == productId);
            if (removed == 0)
                throw new DomainException("El plato no forma parte de este menú del día.");

            UpdatedAt = DateTime.UtcNow;
        }

        public bool ToggleItemAvailability(Guid productId)
        {
            var item = _items.FirstOrDefault(i => i.ProductId == productId)
                ?? throw new DomainException("El plato no forma parte de este menú del día.");

            item.ToggleAvailability();
            UpdatedAt = DateTime.UtcNow;
            return item.IsAvailable;
        }

        public void SetItemAvailability(Guid productId, bool isAvailable)
        {
            var item = _items.FirstOrDefault(i => i.ProductId == productId)
                ?? throw new DomainException("El plato no forma parte de este menú del día.");

            item.SetAvailability(isAvailable);
            UpdatedAt = DateTime.UtcNow;
        }
    }
}
