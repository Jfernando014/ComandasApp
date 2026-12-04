using ComandasApp.Domain.Common.Exceptions;

namespace ComandasApp.Domain.Entities
{
    public class OrderItem
    {
        public Guid Id { get; private set; }
        public Guid OrderId { get; private set; }
        public Guid ProductId { get; private set; }
        public Product Product { get; private set; } = null!;
        public int Quantity { get; private set; }
        public decimal UnitPrice { get; private set; }
        public string? Notes { get; private set; }
        public int? PlateNumber { get; private set; }

        private OrderItem() { } // Para EF Core

        internal OrderItem(Guid productId, int quantity, decimal unitPrice, string? notes, int? plateNumber = null)
        {
            if (quantity <= 0)
                throw new DomainException("La cantidad debe ser mayor a cero.");

            if (unitPrice < 0)
                throw new DomainException("El precio unitario no puede ser negativo.");

            if (plateNumber.HasValue && plateNumber.Value <= 0)
                throw new DomainException("El número de plato debe ser mayor a cero.");

            Id = Guid.NewGuid();
            ProductId = productId;
            Quantity = quantity;
            UnitPrice = unitPrice;
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
            PlateNumber = plateNumber;
        }

        public void UpdateQuantity(int newQuantity)
        {
            if (newQuantity <= 0)
                throw new DomainException("La cantidad debe ser mayor a cero.");

            Quantity = newQuantity;
        }

        public void UpdateNotes(string? notes)
        {
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        }

        public decimal GetTotal() => Quantity * UnitPrice;
    }
}
