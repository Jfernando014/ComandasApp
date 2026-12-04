using ComandasApp.Application.Features.Tables.Commands;
using ComandasApp.Contracts.Tables;
using HotChocolate.Types;
using MediatR;

namespace ComandasApp.GraphQL.Mutations
{
    [ExtendObjectType(typeof(OrderMutation))]
    public class TableMutation
    {
        public async Task<TableDto> CreateTable(
            CreateTableCommand input,
            [Service] IMediator mediator,
            CancellationToken cancellationToken)
        {
            return await mediator.Send(input, cancellationToken);
        }

        public async Task<TableDto> UpdateTable(
            UpdateTableCommand input,
            [Service] IMediator mediator,
            CancellationToken cancellationToken)
        {
            return await mediator.Send(input, cancellationToken);
        }

        public async Task<bool> ToggleTableActive(
            Guid tableId,
            [Service] IMediator mediator,
            CancellationToken cancellationToken)
        {
            return await mediator.Send(new ToggleTableActiveCommand(tableId), cancellationToken);
        }
    }
}
