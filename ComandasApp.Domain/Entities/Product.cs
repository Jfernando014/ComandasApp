using ComandasApp.Domain.Common.Exceptions;

namespace ComandasApp.Domain.Entities
{
    public class Product
    {
        public Guid Id { get; private set; }
        public Guid? CategoryId { get; private set; }
        public MenuCategory? Category { get; private set; }
        public string Name { get; private set; } = string.Empty;
        public string Description { get; private set; } = string.Empty;
        public string Icon { get; private set; } = "restaurant_menu";
        public decimal Price { get; private set; }
        public bool IsAvailable { get; private set; }

        private Product() { } // Para EF Core

        private Product(string name, string description, decimal price, Guid? categoryId, string icon)
        {
            Id = Guid.NewGuid();
            Name = name;
            Description = description;
            Price = price;
            CategoryId = categoryId;
            Icon = icon;
            IsAvailable = true;
        }

        public static Product Create(
            string name,
            string description,
            decimal price,
            Guid? categoryId = null,
            string? icon = null)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new DomainException("El nombre del producto no puede estar vacío.");

            if (price < 0)
                throw new DomainException("El precio del producto no puede ser negativo.");

            var normalizedIcon = string.IsNullOrWhiteSpace(icon) ? "restaurant_menu" : icon.Trim();

            return new Product(name.Trim(), description?.Trim() ?? string.Empty, price, categoryId, normalizedIcon);
        }

        public void UpdateDetails(
            string name,
            string description,
            decimal price,
            Guid? categoryId = null,
            string? icon = null)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new DomainException("El nombre del producto no puede estar vacío.");

            if (price < 0)
                throw new DomainException("El precio del producto no puede ser negativo.");

            Name = name.Trim();
            Description = description?.Trim() ?? string.Empty;
            Price = price;

            if (categoryId.HasValue)
                CategoryId = categoryId;

            if (!string.IsNullOrWhiteSpace(icon))
                Icon = icon.Trim();
        }

        public void AssignCategory(Guid categoryId)
        {
            if (categoryId == Guid.Empty)
                throw new DomainException("La categoría del producto no es válida.");

            CategoryId = categoryId;
        }

        public void SetAvailability(bool isAvailable)
        {
            IsAvailable = isAvailable;
        }

        public void ToggleAvailability()
        {
            IsAvailable = !IsAvailable;
        }
    }
}
