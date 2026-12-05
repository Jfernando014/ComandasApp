using ComandasApp.Application.Common;
using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Application.Interfaces.Services;
using ComandasApp.Domain.Common.Exceptions;
using MediatR;

namespace ComandasApp.Application.Features.Orders.Commands
{
    public record AddItemsToOrderCommand(
        Guid OrderId,
        List<CreateOrderItemInput> Items,
        int? AdditionalGuests = null) : IRequest<bool>;

    public class AddItemsToOrderCommandHandler : IRequestHandler<AddItemsToOrderCommand, bool>
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IProductRepository _productRepository;
        private readonly IDailyMenuRepository _dailyMenuRepository;
        private readonly IOrderNotificationService _notificationService;

        public AddItemsToOrderCommandHandler(
            IOrderRepository orderRepository,
            IProductRepository productRepository,
            IDailyMenuRepository dailyMenuRepository,
            IOrderNotificationService notificationService)
        {
            _orderRepository = orderRepository;
            _productRepository = productRepository;
            _dailyMenuRepository = dailyMenuRepository;
            _notificationService = notificationService;
        }

        public async Task<bool> Handle(AddItemsToOrderCommand request, CancellationToken cancellationToken)
        {
            if (request.Items == null || request.Items.Count == 0)
                throw new DomainException("Debes indicar al menos un ítem para agregar al pedido.");

            var order = await _orderRepository.GetByIdAsync(request.OrderId, cancellationToken)
                ?? throw new DomainException("Pedido no encontrado.");

            var products = await _productRepository.GetByIdsAsync(
                request.Items.Select(i => i.ProductId),
                cancellationToken);
            var productMap = products.ToDictionary(p => p.Id);

            var todayMenu = await _dailyMenuRepository.GetByDateAsync(RestaurantClock.Today(), cancellationToken)
                ?? await _dailyMenuRepository.GetLatestAsync(cancellationToken);
            var dailyBasePrice = todayMenu?.BasePrice ?? 0m;

            foreach (var item in request.Items)
            {
                if (!productMap.TryGetValue(item.ProductId, out var product))
                    throw new DomainException($"El producto con identificador '{item.ProductId}' no existe.");

                if (!product.IsAvailable)
                    throw new DomainException($"El plato '{product.Name}' está agotado o no disponible hoy.");

                var authoritativeUnitPrice = product.Category?.UsesDailyBasePrice == true
                    ? dailyBasePrice + product.Price
                    : product.Price;

                order.AddItem(item.ProductId, item.Quantity, authoritativeUnitPrice, item.Notes, item.PlateNumber);
            }

            if (request.AdditionalGuests is > 0)
            {
                order.UpdateGuestCount(order.GuestCount + request.AdditionalGuests.Value);
            }

            await _orderRepository.UpdateAsync(order, cancellationToken);
            await _orderRepository.SaveChangesAsync(cancellationToken);

            await _notificationService.NotifyOrderUpdatedAsync(order.Id, order.TableNumber);
            return true;
        }
    }

    public record CancelOrderCommand(Guid OrderId) : IRequest<bool>;

    public class CancelOrderCommandHandler : IRequestHandler<CancelOrderCommand, bool>
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IOrderNotificationService _notificationService;

        public CancelOrderCommandHandler(
            IOrderRepository orderRepository,
            IOrderNotificationService notificationService)
        {
            _orderRepository = orderRepository;
            _notificationService = notificationService;
        }

        public async Task<bool> Handle(CancelOrderCommand request, CancellationToken cancellationToken)
        {
            var order = await _orderRepository.GetByIdAsync(request.OrderId, cancellationToken)
                ?? throw new DomainException("Pedido no encontrado.");

            order.Cancel();

            await _orderRepository.UpdateAsync(order, cancellationToken);
            await _orderRepository.SaveChangesAsync(cancellationToken);

            await _notificationService.NotifyOrderStatusChangedAsync(order.Id, order.Status.ToString());
            return true;
        }
    }
}
