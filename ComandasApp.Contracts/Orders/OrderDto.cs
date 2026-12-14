namespace ComandasApp.Contracts.Orders
{
    public class PaymentDto
    {
        public Guid Id { get; set; }
        public Guid OrderId { get; set; }
        public decimal Amount { get; set; }
        public decimal? AmountReceived { get; set; }
        public decimal ChangeAmount { get; set; }
        public string Method { get; set; } = string.Empty;
        public string MethodLabel { get; set; } = string.Empty;
        public string? Reference { get; set; }
        public DateTime PaidAt { get; set; }
    }

    public class OrderDto
    {
        public Guid Id { get; set; }
        public int OrderNumber { get; set; }
        public Guid? TableId { get; set; }
        public string TableNumber { get; set; } = string.Empty;
        public string? CustomerName { get; set; }
        public int GuestCount { get; set; }
        public string? Notes { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? StartedPreparingAt { get; set; }
        public DateTime? ReadyAt { get; set; }
        public DateTime? DeliveredAt { get; set; }
        public DateTime? CancelledAt { get; set; }
        public bool IsPaid { get; set; }
        public PaymentDto? Payment { get; set; }
        public List<OrderItemDto> Items { get; set; } = new();
    }

    public class OrderItemDto
    {
        public Guid Id { get; set; }
        public Guid ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? CategoryName { get; set; }
        public int Quantity { get; set; }
        public string? Notes { get; set; }
        public decimal UnitPrice { get; set; }
        public int? PlateNumber { get; set; }
    }
}
