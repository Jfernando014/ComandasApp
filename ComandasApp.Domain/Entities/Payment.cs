using ComandasApp.Domain.Common.Exceptions;

namespace ComandasApp.Domain.Entities
{
    public class Payment
    {
        public Guid Id { get; private set; }
        public Guid OrderId { get; private set; }
        public decimal Amount { get; private set; }
        public decimal? AmountReceived { get; private set; }
        public decimal ChangeAmount { get; private set; }
        public PaymentMethod Method { get; private set; }
        public string? Reference { get; private set; }
        public DateTime PaidAt { get; private set; }

        private Payment() { } // Para EF Core

        private Payment(
            Guid orderId,
            decimal amount,
            PaymentMethod method,
            decimal? amountReceived,
            decimal changeAmount,
            string? reference)
        {
            Id = Guid.NewGuid();
            OrderId = orderId;
            Amount = amount;
            Method = method;
            AmountReceived = amountReceived;
            ChangeAmount = changeAmount;
            Reference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();
            PaidAt = DateTime.UtcNow;
        }

        public static Payment Create(
            Guid orderId,
            decimal amount,
            PaymentMethod method,
            decimal? amountReceived = null,
            string? reference = null)
        {
            if (orderId == Guid.Empty)
                throw new DomainException("El identificador del pedido no es válido.");

            if (amount < 0)
                throw new DomainException("El monto del pago no puede ser negativo.");

            decimal? normalizedReceived = amountReceived;
            decimal changeAmount = 0m;

            if (method == PaymentMethod.Cash && amountReceived.HasValue)
            {
                if (amountReceived.Value < amount)
                    throw new DomainException("El monto recibido en efectivo no puede ser menor al total a pagar.");

                changeAmount = amountReceived.Value - amount;
            }
            else if (method != PaymentMethod.Cash)
            {
                normalizedReceived = amount;
            }

            return new Payment(orderId, amount, method, normalizedReceived, changeAmount, reference);
        }
    }
}
