using ComandasApp.Application.Interfaces.Services;
using ComandasApp.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace ComandasApp.Services
{
    public class OrderNotificationService : IOrderNotificationService
    {
        private readonly IHubContext<OrderHub> _hubContext;

        public OrderNotificationService(IHubContext<OrderHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public async Task NotifyOrderCreatedAsync(Guid orderId, string tableNumber)
        {
            await _hubContext.Clients.All.SendAsync("OrderCreated", orderId, tableNumber);
        }

        public async Task NotifyOrderStatusChangedAsync(Guid orderId, string newStatus)
        {
            await _hubContext.Clients.All.SendAsync("OrderStatusChanged", orderId, newStatus);
        }

        public async Task NotifyOrderUpdatedAsync(Guid orderId, string tableNumber)
        {
            await _hubContext.Clients.All.SendAsync("OrderUpdated", orderId, tableNumber);
        }

        public async Task NotifyDailyMenuUpdatedAsync(DateOnly date)
        {
            await _hubContext.Clients.All.SendAsync("DailyMenuUpdated", date.ToString("yyyy-MM-dd"));
        }
    }
}
