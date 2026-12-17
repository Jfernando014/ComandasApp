using ComandasApp.Domain.Common.Exceptions;

namespace ComandasApp.Domain.Entities
{
    public class Order
    {
        public Guid Id { get; private set; }
        public int OrderNumber { get; private set; }
        public Guid? TableId { get; private set; }
        public Table? Table { get; private set; }
        public string TableNumber { get; private set; } = string.Empty;
        public string? CustomerName { get; private set; }
        public int GuestCount { get; private set; } = 1;
        public string? Notes { get; private set; }
        public DateTime CreatedAt { get; private set; }
        public DateTime? StartedPreparingAt { get; private set; }
        public DateTime? ReadyAt { get; private set; }
        public DateTime? DeliveredAt { get; private set; }
        public DateTime? CancelledAt { get; private set; }
        public OrderStatus Status { get; private set; }
        public Payment? Payment { get; private set; }
        public bool IsPaid => Payment != null;

        private readonly List<OrderItem> _items = new();
        public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

        private Order() { } // Para EF Core

        private Order(
            string tableNumber,
            string? customerName,
            Guid? tableId,
            int guestCount,
            int orderNumber,
            string? notes)
        {
            Id = Guid.NewGuid();
            TableNumber = tableNumber.Trim();
            CustomerName = string.IsNullOrWhiteSpace(customerName) ? null : customerName.Trim();
            TableId = tableId;
            GuestCount = guestCount;
            OrderNumber = orderNumber;
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
            CreatedAt = DateTime.UtcNow;
            Status = OrderStatus.Pending;
        }

        public static Order Create(
            string tableNumber,
            string? customerName = null,
            Guid? tableId = null,
            int guestCount = 1,
            int orderNumber = 0,
            string? notes = null)
        {
            if (string.IsNullOrWhiteSpace(tableNumber))
                throw new DomainException("El número de mesa es obligatorio.");

            if (guestCount <= 0)
                throw new DomainException("La cantidad de comensales debe ser mayor a cero.");

            if (orderNumber < 0)
                throw new DomainException("El número consecutivo del pedido no puede ser negativo.");

            return new Order(tableNumber, customerName, tableId, guestCount, orderNumber, notes);
        }

        public void AddItem(Guid productId, int quantity, decimal unitPrice, string? notes = null, int? plateNumber = null)
        {
            if (Status != OrderStatus.Pending && Status != OrderStatus.Preparing)
                throw new DomainException("No se pueden agregar productos a un pedido que ya está listo, entregado o cancelado.");

            var item = new OrderItem(productId, quantity, unitPrice, notes, plateNumber);
            _items.Add(item);
        }

        public void UpdateItemQuantity(Guid orderItemId, int newQuantity)
        {
            if (Status != OrderStatus.Pending && Status != OrderStatus.Preparing)
                throw new DomainException("No se pueden modificar productos de un pedido que ya está listo, entregado o cancelado.");

            var item = _items.FirstOrDefault(i => i.Id == orderItemId)
                ?? throw new DomainException("El ítem del pedido no fue encontrado.");

            item.UpdateQuantity(newQuantity);
        }

        public void RemoveItem(Guid orderItemId)
        {
            if (Status != OrderStatus.Pending && Status != OrderStatus.Preparing)
                throw new DomainException("No se pueden eliminar productos de un pedido que ya está listo, entregado o cancelado.");

            var item = _items.FirstOrDefault(i => i.Id == orderItemId)
                ?? throw new DomainException("El ítem del pedido no fue encontrado.");

            _items.Remove(item);
        }

        public void UpdateGuestCount(int guestCount)
        {
            if (guestCount <= 0)
                throw new DomainException("La cantidad de comensales debe ser mayor a cero.");

            GuestCount = guestCount;
        }

        public void UpdateNotes(string? notes)
        {
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        }

        public void TransferToTable(Table targetTable)
        {
            if (targetTable is null)
                throw new DomainException("La mesa destino es obligatoria.");

            if (!targetTable.IsActive)
                throw new DomainException($"La mesa {targetTable.Code} no se encuentra activa.");

            if (Status == OrderStatus.Delivered || Status == OrderStatus.Cancelled)
                throw new DomainException("No se puede cambiar de mesa una comanda entregada o cancelada.");

            if (TableId == targetTable.Id)
                throw new DomainException($"La comanda ya pertenece a la mesa {targetTable.Code}.");

            TableId = targetTable.Id;
            TableNumber = targetTable.Number.ToString();
            CustomerName = $"Mesa {targetTable.Number}";
        }

        public decimal GetTotalAmount()
        {
            return _items.Sum(i => i.GetTotal());
        }

        public void ChangeStatus(OrderStatus newStatus)
        {
            if (Status == newStatus)
                return;

            if (Status == OrderStatus.Cancelled || Status == OrderStatus.Delivered)
                throw new DomainException($"No se puede cambiar el estado de un pedido que ya está en '{Status}'.");

            var isValidTransition = (Status, newStatus) switch
            {
                (OrderStatus.Pending, OrderStatus.Preparing) => true,
                (OrderStatus.Pending, OrderStatus.Cancelled) => true,
                (OrderStatus.Preparing, OrderStatus.Ready) => true,
                (OrderStatus.Preparing, OrderStatus.Cancelled) => true,
                (OrderStatus.Ready, OrderStatus.Delivered) => true,
                _ => false
            };

            if (!isValidTransition)
                throw new DomainException($"Transición de estado no permitida: de '{Status}' a '{newStatus}'.");

            Status = newStatus;
            var now = DateTime.UtcNow;

            switch (newStatus)
            {
                case OrderStatus.Preparing:
                    StartedPreparingAt ??= now;
                    break;
                case OrderStatus.Ready:
                    ReadyAt ??= now;
                    break;
                case OrderStatus.Delivered:
                    DeliveredAt ??= now;
                    break;
                case OrderStatus.Cancelled:
                    CancelledAt ??= now;
                    break;
            }
        }

        public void Cancel()
        {
            if (Status == OrderStatus.Delivered || Status == OrderStatus.Ready)
                throw new DomainException("No se puede cancelar un pedido que ya está listo o fue entregado.");

            if (Payment != null)
                throw new DomainException("No se puede cancelar un pedido que ya fue pagado.");

            if (Status == OrderStatus.Cancelled)
                return;

            Status = OrderStatus.Cancelled;
            CancelledAt ??= DateTime.UtcNow;
        }

        public Payment CompleteWithPayment(
            PaymentMethod method,
            decimal? amountReceived = null,
            string? reference = null)
        {
            if (Status == OrderStatus.Cancelled)
                throw new DomainException("No se puede registrar pago sobre un pedido cancelado.");

            if (Payment != null)
                throw new DomainException("Este pedido ya tiene un pago registrado.");

            if (_items.Count == 0)
                throw new DomainException("No se puede cobrar un pedido sin productos.");

            var payment = Payment.Create(Id, GetTotalAmount(), method, amountReceived, reference);
            Payment = payment;

            var now = DateTime.UtcNow;
            if (Status != OrderStatus.Delivered)
            {
                StartedPreparingAt ??= now;
                ReadyAt ??= now;
                DeliveredAt ??= now;
                Status = OrderStatus.Delivered;
            }

            return payment;
        }
    }
}
