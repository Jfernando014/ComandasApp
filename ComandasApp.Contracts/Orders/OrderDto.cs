namespace ComandasApp.Contracts.Orders
{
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
