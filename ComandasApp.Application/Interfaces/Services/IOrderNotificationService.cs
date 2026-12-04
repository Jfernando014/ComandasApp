namespace ComandasApp.Application.Interfaces.Services
{
    public interface IOrderNotificationService
    {
        Task NotifyOrderCreatedAsync(Guid orderId, string tableNumber);
        Task NotifyOrderStatusChangedAsync(Guid orderId, string newStatus);
        Task NotifyOrderUpdatedAsync(Guid orderId, string tableNumber) => Task.CompletedTask;
        Task NotifyDailyMenuUpdatedAsync(DateOnly date) => Task.CompletedTask;
    }
}
