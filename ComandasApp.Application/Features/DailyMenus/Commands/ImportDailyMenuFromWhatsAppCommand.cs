using ComandasApp.Application.Common;
using ComandasApp.Application.Features.DailyMenus.Services;
using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Contracts.Menu;
using MediatR;

namespace ComandasApp.Application.Features.DailyMenus.Commands
{
    public record ImportDailyMenuFromWhatsAppCommand(
        string RawText,
        DateOnly? Date = null,
        decimal? OverrideBasePrice = null,
        string? OverrideTitle = null) : IRequest<WhatsAppImportResultDto>;

    public class ImportDailyMenuFromWhatsAppCommandHandler
        : IRequestHandler<ImportDailyMenuFromWhatsAppCommand, WhatsAppImportResultDto>
    {
        private readonly IDailyMenuRepository _dailyMenuRepository;
        private readonly IProductRepository _productRepository;
        private readonly IMediator _mediator;

        public ImportDailyMenuFromWhatsAppCommandHandler(
            IDailyMenuRepository dailyMenuRepository,
            IProductRepository productRepository,
            IMediator mediator)
        {
            _dailyMenuRepository = dailyMenuRepository;
            _productRepository = productRepository;
            _mediator = mediator;
        }

        public async Task<WhatsAppImportResultDto> Handle(
            ImportDailyMenuFromWhatsAppCommand request,
            CancellationToken cancellationToken)
        {
            var parsed = WhatsAppMenuParser.Parse(request.RawText);
            var targetDate = request.Date ?? RestaurantClock.Today();

            // Determinar precio base: override > detectado en texto > menú existente de la fecha > último menú registrado
            decimal effectiveBasePrice;
            if (request.OverrideBasePrice.HasValue)
            {
                effectiveBasePrice = request.OverrideBasePrice.Value;
            }
            else if (parsed.BasePrice.HasValue)
            {
                effectiveBasePrice = parsed.BasePrice.Value;
            }
            else
            {
                var existingOrLatest = await _dailyMenuRepository.GetByDateAsync(targetDate, cancellationToken)
                    ?? await _dailyMenuRepository.GetLatestAsync(cancellationToken);
                effectiveBasePrice = existingOrLatest?.BasePrice ?? 0m;
            }

            var productsBeforeCount = (await _productRepository.GetAllAsync(cancellationToken: cancellationToken)).Count;

            var sectionInputs = parsed.Sections.Select(section =>
            {
                var isProtein = WhatsAppMenuParser.NormalizeText(section.CategoryName) == "proteina";

                var dishes = section.Dishes.Select(dish =>
                {
                    var extraPrice = dish.ExtraPrice;
                    if (extraPrice == 0m && dish.ExplicitFullPrice.HasValue)
                    {
                        extraPrice = isProtein && effectiveBasePrice > 0
                            ? Math.Max(0m, dish.ExplicitFullPrice.Value - effectiveBasePrice)
                            : dish.ExplicitFullPrice.Value;
                    }

                    return new DailyMenuDishInput(
                        dish.Name,
                        extraPrice,
                        Description: null,
                        Icon: dish.SuggestedIcon);
                }).ToList();

                return new DailyMenuSectionInput(section.CategoryName, dishes);
            }).ToList();

            var publishCommand = new PublishDailyMenuCommand(
                Date: targetDate,
                BasePrice: effectiveBasePrice,
                Title: request.OverrideTitle ?? parsed.Title ?? "Menú del Día",
                Notes: parsed.Notes,
                Sections: sectionInputs,
                SourceText: request.RawText);

            var dailyMenuDto = await _mediator.Send(publishCommand, cancellationToken);

            var productsAfterCount = (await _productRepository.GetAllAsync(cancellationToken: cancellationToken)).Count;
            var importedItemsCount = dailyMenuDto.Sections.Sum(s => s.Items.Count);

            return new WhatsAppImportResultDto
            {
                DailyMenu = dailyMenuDto,
                ImportedItemsCount = importedItemsCount,
                CreatedProductsCount = Math.Max(0, productsAfterCount - productsBeforeCount),
                DetectedBasePrice = parsed.BasePrice,
                Warnings = parsed.Warnings
            };
        }
    }
}
