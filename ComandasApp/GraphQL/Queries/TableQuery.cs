using ComandasApp.Application.Features.Tables.Queries;
using ComandasApp.Contracts.Tables;
using HotChocolate.Types;
using MediatR;

namespace ComandasApp.GraphQL.Queries
{
    [ExtendObjectType(typeof(OrderQuery))]
    public class TableQuery
    {
        public async Task<List<TableDto>> GetTables(
            bool onlyActive,
            [Service] IMediator mediator,
            CancellationToken cancellationToken)
        {
            return await mediator.Send(new GetTablesQuery(onlyActive), cancellationToken);
        }
    }
}
