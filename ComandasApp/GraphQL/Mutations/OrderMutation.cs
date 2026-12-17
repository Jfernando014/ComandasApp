using ComandasApp.Application.Features.Orders.Commands;
using ComandasApp.Contracts.Orders;
using ComandasApp.Domain.Entities;
using MediatR;

namespace ComandasApp.GraphQL.Mutations
{
    public class OrderMutation
    {
        public async Task<Guid> CreateOrder(
            CreateOrderCommand input,
            [Service] IMediator mediator,
            CancellationToken cancellationToken)
        {
            return await mediator.Send(input, cancellationToken);
        }

        public async Task<bool> UpdateOrderStatus(
            Guid orderId,
            OrderStatus newStatus,
            [Service] IMediator mediator,
            CancellationToken cancellationToken)
        {
            await mediator.Send(new UpdateOrderStatusCommand(orderId, newStatus), cancellationToken);
            return true;
        }

        public async Task<bool> AddItemsToOrder(
            AddItemsToOrderCommand input,
            [Service] IMediator mediator,
            CancellationToken cancellationToken)
        {
            return await mediator.Send(input, cancellationToken);
        }

        public async Task<bool> CancelOrder(
            Guid orderId,
            [Service] IMediator mediator,
            CancellationToken cancellationToken)
        {
            return await mediator.Send(new CancelOrderCommand(orderId), cancellationToken);
        }

        public async Task<PaymentDto> PayAndCloseOrder(
            PayAndCloseOrderCommand input,
            [Service] IMediator mediator,
            CancellationToken cancellationToken)
        {
            return await mediator.Send(input, cancellationToken);
        }

        public async Task<bool> TransferOrderTable(
            Guid orderId,
            Guid targetTableId,
            [Service] IMediator mediator,
            CancellationToken cancellationToken)
        {
            return await mediator.Send(new TransferOrderTableCommand(orderId, targetTableId), cancellationToken);
        }
    }
}
