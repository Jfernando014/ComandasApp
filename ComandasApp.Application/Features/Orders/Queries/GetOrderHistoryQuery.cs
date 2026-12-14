using ComandasApp.Application.Common;
using ComandasApp.Application.Features.Orders.Services;
using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Contracts.Analytics;
using ComandasApp.Domain.Entities;
using MediatR;

namespace ComandasApp.Application.Features.Orders.Queries
{
    public record GetOrderHistoryQuery(DateOnly? Date = null) : IRequest<OrderHistoryDayDto>;

    public class GetOrderHistoryQueryHandler : IRequestHandler<GetOrderHistoryQuery, OrderHistoryDayDto>
    {
        private readonly IOrderRepository _orderRepository;

        public GetOrderHistoryQueryHandler(IOrderRepository orderRepository)
        {
            _orderRepository = orderRepository;
        }

        public async Task<OrderHistoryDayDto> Handle(GetOrderHistoryQuery request, CancellationToken cancellationToken)
        {
            var targetDate = request.Date ?? RestaurantClock.Today();
            var (utcStart, utcEnd) = RestaurantClock.GetUtcRangeForDate(targetDate);

            var orders = await _orderRepository.GetOrdersByDateRangeAsync(utcStart, utcEnd, cancellationToken);

            var validOrders = orders.Where(o => o.Status != OrderStatus.Cancelled).ToList();
            var paidOrders = validOrders.Where(o => o.Payment != null).ToList();

            return new OrderHistoryDayDto
            {
                Date = targetDate,
                TotalOrders = validOrders.Count,
                PaidOrders = paidOrders.Count,
                CancelledOrders = orders.Count(o => o.Status == OrderStatus.Cancelled),
                TotalRevenue = validOrders.Sum(o => o.GetTotalAmount()),
                CashTotal = paidOrders.Where(o => o.Payment!.Method == PaymentMethod.Cash).Sum(o => o.Payment!.Amount),
                CardTotal = paidOrders.Where(o => o.Payment!.Method == PaymentMethod.Card).Sum(o => o.Payment!.Amount),
                TransferTotal = paidOrders.Where(o => o.Payment!.Method == PaymentMethod.Transfer).Sum(o => o.Payment!.Amount),
                Orders = orders.Select(OrderMapper.ToDto).ToList()
            };
        }
    }
}
