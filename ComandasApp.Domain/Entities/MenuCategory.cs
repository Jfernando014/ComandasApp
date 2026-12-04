using ComandasApp.Domain.Common.Exceptions;

namespace ComandasApp.Domain.Entities
{
    public class MenuCategory
    {
        public Guid Id { get; private set; }
        public string Name { get; private set; } = string.Empty;
        public string Icon { get; private set; } = "restaurant";
        public int DisplayOrder { get; private set; }
        public bool IsRequired { get; private set; }
        public bool AllowsMultiple { get; private set; }
        public bool UsesDailyBasePrice { get; private set; }
        public bool IsActive { get; private set; }

        private MenuCategory() { } // Para EF Core

        private MenuCategory(
            string name,
            string icon,
            int displayOrder,
            bool isRequired,
            bool allowsMultiple,
            bool usesDailyBasePrice)
        {
            Id = Guid.NewGuid();
            Name = name;
            Icon = icon;
            DisplayOrder = displayOrder;
            IsRequired = isRequired;
            AllowsMultiple = allowsMultiple;
            UsesDailyBasePrice = usesDailyBasePrice;
            IsActive = true;
        }

        public static MenuCategory Create(
            string name,
            string icon = "restaurant",
            int displayOrder = 0,
            bool isRequired = true,
            bool allowsMultiple = false,
            bool usesDailyBasePrice = false)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new DomainException("El nombre de la categoría no puede estar vacío.");

            if (displayOrder < 0)
                throw new DomainException("El orden de visualización no puede ser negativo.");

            var normalizedIcon = string.IsNullOrWhiteSpace(icon) ? "restaurant" : icon.Trim();

            return new MenuCategory(
                name.Trim(),
                normalizedIcon,
                displayOrder,
                isRequired,
                allowsMultiple,
                usesDailyBasePrice);
        }

        public void UpdateDetails(
            string name,
            string icon,
            int displayOrder,
            bool isRequired,
            bool allowsMultiple,
            bool usesDailyBasePrice)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new DomainException("El nombre de la categoría no puede estar vacío.");

            if (displayOrder < 0)
                throw new DomainException("El orden de visualización no puede ser negativo.");

            Name = name.Trim();
            Icon = string.IsNullOrWhiteSpace(icon) ? "restaurant" : icon.Trim();
            DisplayOrder = displayOrder;
            IsRequired = isRequired;
            AllowsMultiple = allowsMultiple;
            UsesDailyBasePrice = usesDailyBasePrice;
        }

        public void SetActive(bool isActive)
        {
            IsActive = isActive;
        }
    }
}
