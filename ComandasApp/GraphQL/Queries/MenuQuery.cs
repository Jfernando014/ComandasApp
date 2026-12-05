using ComandasApp.Application.Features.DailyMenus.Queries;
using ComandasApp.Application.Features.Products.Queries;
using ComandasApp.Contracts.Menu;
using HotChocolate.Types;
using MediatR;

namespace ComandasApp.GraphQL.Queries
{
    [ExtendObjectType(typeof(OrderQuery))]
    public class MenuQuery
    {
        public async Task<DailyMenuDto?> GetTodayMenu(
            DateOnly? date,
            [Service] IMediator mediator,
            CancellationToken cancellationToken)
        {
            return await mediator.Send(new GetDailyMenuQuery(date, FallbackToLatest: true), cancellationToken);
        }

        public async Task<WhatsAppMenuMessageDto?> GetTodayMenuWhatsAppText(
            DateOnly? date,
            [Service] IMediator mediator,
            CancellationToken cancellationToken)
        {
            return await mediator.Send(new GetDailyMenuWhatsAppTextQuery(date), cancellationToken);
        }

        public async Task<List<MenuCategoryDto>> GetMenuCategories(
            [Service] IMediator mediator,
            CancellationToken cancellationToken,
            bool onlyActive = true)
        {
            return await mediator.Send(new GetMenuCategoriesQuery(onlyActive), cancellationToken);
        }

        public async Task<List<ProductDto>> GetProducts(
            [Service] IMediator mediator,
            CancellationToken cancellationToken,
            bool onlyAvailable = false)
        {
            return await mediator.Send(new GetProductsQuery(onlyAvailable), cancellationToken);
        }
    }
}
