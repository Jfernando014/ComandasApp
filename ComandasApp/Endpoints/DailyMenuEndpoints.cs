using ComandasApp.Application.Features.DailyMenus.Commands;
using ComandasApp.Application.Features.DailyMenus.Queries;
using ComandasApp.Application.Features.Products.Queries;
using ComandasApp.Domain.Common.Exceptions;
using MediatR;

namespace ComandasApp.Endpoints
{
    public record ImportWhatsAppMenuRequest(
        string? RawText = null,
        string? Text = null,
        string? Message = null,
        DateOnly? Date = null,
        decimal? OverrideBasePrice = null,
        string? OverrideTitle = null);

    public static class DailyMenuEndpoints
    {
        public static RouteGroupBuilder MapDailyMenuEndpoints(this WebApplication app)
        {
            var group = app.MapGroup("/api/daily-menu")
                .WithTags("DailyMenu");

            group.MapGet("/today", async (
                DateOnly? date,
                IMediator mediator,
                CancellationToken cancellationToken) =>
            {
                var menu = await mediator.Send(new GetDailyMenuQuery(date, FallbackToLatest: true), cancellationToken);
                return menu is not null
                    ? Results.Ok(menu)
                    : Results.NotFound(new { error = "No existe un menú del día publicado aún." });
            });

            group.MapGet("/today/whatsapp-text", async (
                DateOnly? date,
                IMediator mediator,
                CancellationToken cancellationToken) =>
            {
                var message = await mediator.Send(new GetDailyMenuWhatsAppTextQuery(date), cancellationToken);
                return message is not null
                    ? Results.Ok(message)
                    : Results.NotFound(new { error = "No existe un menú del día publicado para compartir." });
            });

            group.MapGet("/categories", async (
                bool? onlyActive,
                IMediator mediator,
                CancellationToken cancellationToken) =>
            {
                var categories = await mediator.Send(
                    new GetMenuCategoriesQuery(onlyActive ?? true),
                    cancellationToken);
                return Results.Ok(categories);
            });

            group.MapPost("/import-whatsapp", async (
                HttpContext httpContext,
                ImportWhatsAppMenuRequest request,
                IConfiguration configuration,
                IMediator mediator,
                CancellationToken cancellationToken) =>
            {
                if (!IsAuthorizedWebhook(httpContext, configuration))
                    return Results.Unauthorized();

                var rawText = request.RawText ?? request.Text ?? request.Message ?? string.Empty;

                try
                {
                    var result = await mediator.Send(
                        new ImportDailyMenuFromWhatsAppCommand(
                            rawText,
                            request.Date,
                            request.OverrideBasePrice,
                            request.OverrideTitle),
                        cancellationToken);

                    return Results.Ok(result);
                }
                catch (DomainException ex)
                {
                    return Results.BadRequest(new { error = ex.Message });
                }
            });

            group.MapPost("/publish", async (
                HttpContext httpContext,
                PublishDailyMenuCommand command,
                IConfiguration configuration,
                IMediator mediator,
                CancellationToken cancellationToken) =>
            {
                if (!IsAuthorizedWebhook(httpContext, configuration))
                    return Results.Unauthorized();

                try
                {
                    var result = await mediator.Send(command, cancellationToken);
                    return Results.Ok(result);
                }
                catch (DomainException ex)
                {
                    return Results.BadRequest(new { error = ex.Message });
                }
            });

            group.MapPut("/details", async (
                UpdateDailyMenuDetailsCommand command,
                IMediator mediator,
                CancellationToken cancellationToken) =>
            {
                try
                {
                    var result = await mediator.Send(command, cancellationToken);
                    return Results.Ok(result);
                }
                catch (DomainException ex)
                {
                    return Results.BadRequest(new { error = ex.Message });
                }
            });

            group.MapPost("/dishes", async (
                AddDishToDailyMenuCommand command,
                IMediator mediator,
                CancellationToken cancellationToken) =>
            {
                try
                {
                    var result = await mediator.Send(command, cancellationToken);
                    return Results.Ok(result);
                }
                catch (DomainException ex)
                {
                    return Results.BadRequest(new { error = ex.Message });
                }
            });

            group.MapPatch("/items/{productId:guid}/toggle", async (
                Guid productId,
                DateOnly? date,
                IMediator mediator,
                CancellationToken cancellationToken) =>
            {
                try
                {
                    var isAvailable = await mediator.Send(
                        new ToggleDailyMenuItemAvailabilityCommand(productId, date),
                        cancellationToken);

                    return Results.Ok(new { productId, isAvailable });
                }
                catch (DomainException ex)
                {
                    return Results.BadRequest(new { error = ex.Message });
                }
            });

            group.MapDelete("/items/{productId:guid}", async (
                Guid productId,
                DateOnly? date,
                IMediator mediator,
                CancellationToken cancellationToken) =>
            {
                try
                {
                    await mediator.Send(new RemoveDishFromDailyMenuCommand(productId, date), cancellationToken);
                    return Results.Ok(new { productId, removed = true });
                }
                catch (DomainException ex)
                {
                    return Results.BadRequest(new { error = ex.Message });
                }
            });

            return group;
        }

        private static bool IsAuthorizedWebhook(HttpContext httpContext, IConfiguration configuration)
        {
            var configuredApiKey = configuration["DailyMenuApi:ApiKey"];
            if (string.IsNullOrWhiteSpace(configuredApiKey))
                return true;

            if (httpContext.Request.Headers.TryGetValue("X-Api-Key", out var providedKey) &&
                string.Equals(providedKey.ToString(), configuredApiKey, StringComparison.Ordinal))
            {
                return true;
            }

            return false;
        }
    }
}
