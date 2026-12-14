using ComandasApp.Application.Features.Analytics.Queries;
using ComandasApp.Application.Features.Orders.Queries;
using ComandasApp.Contracts.Analytics;
using HotChocolate.Types;
using MediatR;

namespace ComandasApp.GraphQL.Queries
{
    [ExtendObjectType(typeof(OrderQuery))]
    public class AnalyticsQuery
    {
        public async Task<OrderHistoryDayDto> GetOrderHistory(
            DateOnly? date,
            [Service] IMediator mediator,
            CancellationToken cancellationToken)
        {
            return await mediator.Send(new GetOrderHistoryQuery(date), cancellationToken);
        }

        public async Task<WeeklySalesStatsDto> GetWeeklySalesStats(
            DateOnly? referenceDate,
            [Service] IMediator mediator,
            CancellationToken cancellationToken)
        {
            return await mediator.Send(new GetWeeklySalesStatsQuery(referenceDate), cancellationToken);
        }
    }
}
