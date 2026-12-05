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
            [Service] IMediator mediator,
            CancellationToken cancellationToken,
            bool onlyActive = true)
        {
            return await mediator.Send(new GetTablesQuery(onlyActive), cancellationToken);
        }
    }
}
