namespace ComandasApp.Domain.Entities
{
    public class DailyMenuItem
    {
        public Guid Id { get; private set; }
        public Guid DailyMenuId { get; private set; }
        public Guid ProductId { get; private set; }
        public Product Product { get; private set; } = null!;
        public bool IsAvailable { get; private set; }

        private DailyMenuItem() { } // Para EF Core

        internal DailyMenuItem(Guid dailyMenuId, Guid productId, bool isAvailable = true)
        {
            Id = Guid.NewGuid();
            DailyMenuId = dailyMenuId;
            ProductId = productId;
            IsAvailable = isAvailable;
        }

        public void ToggleAvailability()
        {
            IsAvailable = !IsAvailable;
        }

        public void SetAvailability(bool isAvailable)
        {
            IsAvailable = isAvailable;
        }
    }
}
