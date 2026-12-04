using ComandasApp.Application.Common;
using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Application.Interfaces.Services;
using ComandasApp.Domain.Common.Exceptions;
using ComandasApp.Domain.Entities;
using MediatR;

namespace ComandasApp.Application.Features.Orders.Commands
{
    public record CreateOrderCommand(
        string TableNumber,
        string? CustomerName,
        List<CreateOrderItemInput> Items,
        Guid? TableId = null,
        int GuestCount = 1,
        string? Notes = null) : IRequest<Guid>;

    public record CreateOrderItemInput(
        Guid ProductId,
        int Quantity,
        decimal? UnitPrice = null,
        string? Notes = null,
        int? PlateNumber = null);

    public class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, Guid>
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IProductRepository _productRepository;
        private readonly ITableRepository _tableRepository;
        private readonly IDailyMenuRepository _dailyMenuRepository;
        private readonly IOrderNotificationService _notificationService;

        public CreateOrderCommandHandler(
            IOrderRepository orderRepository,
            IProductRepository productRepository,
            ITableRepository tableRepository,
            IDailyMenuRepository dailyMenuRepository,
            IOrderNotificationService notificationService)
        {
            _orderRepository = orderRepository;
            _productRepository = productRepository;
            _tableRepository = tableRepository;
            _dailyMenuRepository = dailyMenuRepository;
            _notificationService = notificationService;
        }

        public async Task<Guid> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
        {
            if (request.Items == null || request.Items.Count == 0)
                throw new DomainException("El pedido debe incluir al menos un ítem.");

            var table = await ResolveTableAsync(request.TableId, request.TableNumber, cancellationToken);
            var effectiveTableNumber = table?.Number.ToString() ?? request.TableNumber;

            var products = await _productRepository.GetByIdsAsync(
                request.Items.Select(i => i.ProductId),
                cancellationToken);
            var productMap = products.ToDictionary(p => p.Id);

            var todayMenu = await _dailyMenuRepository.GetByDateAsync(RestaurantClock.Today(), cancellationToken)
                ?? await _dailyMenuRepository.GetLatestAsync(cancellationToken);
            var dailyBasePrice = todayMenu?.BasePrice ?? 0m;

            var orderNumber = await _orderRepository.GetNextOrderNumberAsync(cancellationToken);
            var order = Order.Create(
                effectiveTableNumber,
                request.CustomerName,
                table?.Id,
                request.GuestCount > 0 ? request.GuestCount : 1,
                orderNumber,
                request.Notes);

            foreach (var item in request.Items)
            {
                if (!productMap.TryGetValue(item.ProductId, out var product))
                    throw new DomainException($"El producto con identificador '{item.ProductId}' no existe.");

                if (!product.IsAvailable)
                    throw new DomainException($"El plato '{product.Name}' está agotado o no disponible hoy.");

                // El precio siempre se calcula del lado del servidor según catálogo y menú del día
                var authoritativeUnitPrice = product.Category?.UsesDailyBasePrice == true
                    ? dailyBasePrice + product.Price
                    : product.Price;

                order.AddItem(item.ProductId, item.Quantity, authoritativeUnitPrice, item.Notes, item.PlateNumber);
            }

            await _orderRepository.AddAsync(order, cancellationToken);
            await _orderRepository.SaveChangesAsync(cancellationToken);

            await _notificationService.NotifyOrderCreatedAsync(order.Id, order.TableNumber);

            return order.Id;
        }

        private async Task<Table?> ResolveTableAsync(Guid? tableId, string tableNumber, CancellationToken cancellationToken)
        {
            if (tableId.HasValue)
            {
                var byId = await _tableRepository.GetByIdAsync(tableId.Value, cancellationToken)
                    ?? throw new DomainException("La mesa seleccionada no existe.");

                if (!byId.IsActive)
                    throw new DomainException($"La mesa {byId.Code} se encuentra inactiva.");

                return byId;
            }

            if (int.TryParse(tableNumber.Trim(), out var parsedNumber))
            {
                return await _tableRepository.GetByNumberAsync(parsedNumber, cancellationToken);
            }

            return await _tableRepository.GetByCodeAsync(tableNumber, cancellationToken);
        }
    }
}
