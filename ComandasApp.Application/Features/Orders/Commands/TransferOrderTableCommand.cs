using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Application.Interfaces.Services;
using ComandasApp.Domain.Common.Exceptions;
using MediatR;

namespace ComandasApp.Application.Features.Orders.Commands
{
    public record TransferOrderTableCommand(Guid OrderId, Guid TargetTableId) : IRequest<bool>;

    public class TransferOrderTableCommandHandler : IRequestHandler<TransferOrderTableCommand, bool>
    {
        private readonly IOrderRepository _orderRepository;
        private readonly ITableRepository _tableRepository;
        private readonly IOrderNotificationService _notificationService;

        public TransferOrderTableCommandHandler(
            IOrderRepository orderRepository,
            ITableRepository tableRepository,
            IOrderNotificationService notificationService)
        {
            _orderRepository = orderRepository;
            _tableRepository = tableRepository;
            _notificationService = notificationService;
        }

        public async Task<bool> Handle(TransferOrderTableCommand request, CancellationToken cancellationToken)
        {
            var order = await _orderRepository.GetByIdAsync(request.OrderId, cancellationToken)
                ?? throw new DomainException("Pedido no encontrado.");

            var targetTable = await _tableRepository.GetByIdAsync(request.TargetTableId, cancellationToken)
                ?? throw new DomainException("La mesa destino no existe.");

            var existingOnTarget = await _orderRepository.GetActiveOrderByTableIdAsync(targetTable.Id, cancellationToken);
            if (existingOnTarget != null && existingOnTarget.Id != order.Id)
                throw new DomainException($"La mesa {targetTable.Code} ya tiene una comanda activa.");

            order.TransferToTable(targetTable);

            await _orderRepository.UpdateAsync(order, cancellationToken);
            await _orderRepository.SaveChangesAsync(cancellationToken);

            await _notificationService.NotifyOrderUpdatedAsync(order.Id, order.TableNumber);
            return true;
        }
    }
}
