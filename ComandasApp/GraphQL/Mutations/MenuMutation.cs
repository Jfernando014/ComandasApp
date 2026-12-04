using ComandasApp.Application.Features.DailyMenus.Commands;
using ComandasApp.Application.Features.Products.Commands;
using ComandasApp.Contracts.Menu;
using HotChocolate.Types;
using MediatR;

namespace ComandasApp.GraphQL.Mutations
{
    [ExtendObjectType(typeof(OrderMutation))]
    public class MenuMutation
    {
        public async Task<DailyMenuDto> PublishDailyMenu(
            PublishDailyMenuCommand input,
            [Service] IMediator mediator,
            CancellationToken cancellationToken)
        {
            return await mediator.Send(input, cancellationToken);
        }

        public async Task<WhatsAppImportResultDto> ImportDailyMenuFromWhatsApp(
            ImportDailyMenuFromWhatsAppCommand input,
            [Service] IMediator mediator,
            CancellationToken cancellationToken)
        {
            return await mediator.Send(input, cancellationToken);
        }

        public async Task<bool> ToggleDailyMenuItemAvailability(
            Guid productId,
            DateOnly? date,
            [Service] IMediator mediator,
            CancellationToken cancellationToken)
        {
            return await mediator.Send(new ToggleDailyMenuItemAvailabilityCommand(productId, date), cancellationToken);
        }

        public async Task<DailyMenuDto> AddDishToDailyMenu(
            AddDishToDailyMenuCommand input,
            [Service] IMediator mediator,
            CancellationToken cancellationToken)
        {
            return await mediator.Send(input, cancellationToken);
        }

        public async Task<bool> RemoveDishFromDailyMenu(
            Guid productId,
            DateOnly? date,
            [Service] IMediator mediator,
            CancellationToken cancellationToken)
        {
            return await mediator.Send(new RemoveDishFromDailyMenuCommand(productId, date), cancellationToken);
        }

        public async Task<DailyMenuDto> UpdateDailyMenuDetails(
            UpdateDailyMenuDetailsCommand input,
            [Service] IMediator mediator,
            CancellationToken cancellationToken)
        {
            return await mediator.Send(input, cancellationToken);
        }

        public async Task<ProductDto> CreateProduct(
            CreateProductCommand input,
            [Service] IMediator mediator,
            CancellationToken cancellationToken)
        {
            return await mediator.Send(input, cancellationToken);
        }

        public async Task<ProductDto> UpdateProduct(
            UpdateProductCommand input,
            [Service] IMediator mediator,
            CancellationToken cancellationToken)
        {
            return await mediator.Send(input, cancellationToken);
        }

        public async Task<bool> ToggleProductAvailability(
            Guid productId,
            [Service] IMediator mediator,
            CancellationToken cancellationToken)
        {
            return await mediator.Send(new ToggleProductAvailabilityCommand(productId), cancellationToken);
        }
    }
}
