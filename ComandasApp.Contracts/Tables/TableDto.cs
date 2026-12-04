namespace ComandasApp.Contracts.Tables
{
    public class TableDto
    {
        public Guid Id { get; set; }
        public int Number { get; set; }
        public string Code { get; set; } = string.Empty;
        public int Capacity { get; set; }
        public bool IsActive { get; set; }
        public string Status { get; set; } = "Libre";
        public Guid? ActiveOrderId { get; set; }
        public int? ActiveOrderNumber { get; set; }
        public int GuestCount { get; set; }
        public int ItemCount { get; set; }
        public decimal TotalAmount { get; set; }
        public DateTime? OrderCreatedAt { get; set; }
    }
}
