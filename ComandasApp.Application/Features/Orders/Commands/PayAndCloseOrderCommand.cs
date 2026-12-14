using ComandasApp.Application.Features.Orders.Services;
using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Application.Interfaces.Services;
using ComandasApp.Contracts.Orders;
using ComandasApp.Domain.Common.Exceptions;
using ComandasApp.Domain.Entities;
using MediatR;

namespace ComandasApp.Application.Features.Orders.Commands
{
    public record PayAndCloseOrderCommand(
        Guid OrderId,
        PaymentMethod Method,
        decimal? AmountReceived = null,
        string? Reference = null) : IRequest<PaymentDto>;

    public class PayAndCloseOrderCommandHandler : IRequestHandler<PayAndCloseOrderCommand, PaymentDto>
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IOrderNotificationService _notificationService;

        public PayAndCloseOrderCommandHandler(
            IOrderRepository orderRepository,
            IOrderNotificationService notificationService)
        {
            _orderRepository = orderRepository;
            _notificationService = notificationService;
        }

        public async Task<PaymentDto> Handle(PayAndCloseOrderCommand request, CancellationToken cancellationToken)
        {
            var order = await _orderRepository.GetByIdAsync(request.OrderId, cancellationToken)
                ?? throw new DomainException("Pedido no encontrado.");

            var payment = order.CompleteWithPayment(
                request.Method,
                request.AmountReceived,
                request.Reference);

            await _orderRepository.UpdateAsync(order, cancellationToken);
            await _orderRepository.SaveChangesAsync(cancellationToken);

            await _notificationService.NotifyOrderStatusChangedAsync(order.Id, order.Status.ToString());

            return OrderMapper.ToPaymentDto(payment);
        }
    }
}
