using ComandasApp.Application.Common;
using ComandasApp.Application.Features.DailyMenus.Services;
using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Application.Interfaces.Services;
using ComandasApp.Contracts.Menu;
using ComandasApp.Domain.Common.Exceptions;
using ComandasApp.Domain.Entities;
using MediatR;

namespace ComandasApp.Application.Features.DailyMenus.Commands
{
    public record DailyMenuDishInput(string Name, decimal ExtraPrice = 0m, string? Description = null, string? Icon = null);

    public record DailyMenuSectionInput(string CategoryName, List<DailyMenuDishInput> Dishes);

    public record PublishDailyMenuCommand(
        DateOnly? Date,
        decimal BasePrice,
        string? Title,
        string? Notes,
        List<DailyMenuSectionInput> Sections,
        string? SourceText = null) : IRequest<DailyMenuDto>;

    public class PublishDailyMenuCommandHandler : IRequestHandler<PublishDailyMenuCommand, DailyMenuDto>
    {
        private readonly IDailyMenuRepository _dailyMenuRepository;
        private readonly IMenuCategoryRepository _categoryRepository;
        private readonly IProductRepository _productRepository;
        private readonly IOrderNotificationService _notificationService;

        public PublishDailyMenuCommandHandler(
            IDailyMenuRepository dailyMenuRepository,
            IMenuCategoryRepository categoryRepository,
            IProductRepository productRepository,
            IOrderNotificationService notificationService)
        {
            _dailyMenuRepository = dailyMenuRepository;
            _categoryRepository = categoryRepository;
            _productRepository = productRepository;
            _notificationService = notificationService;
        }

        public async Task<DailyMenuDto> Handle(PublishDailyMenuCommand request, CancellationToken cancellationToken)
        {
            if (request.Sections == null || request.Sections.Count == 0)
                throw new DomainException("Debes incluir al menos una categoría con platos para publicar el menú del día.");

            var today = RestaurantClock.Today();
            var targetDate = request.Date ?? today;

            var existingCategories = await _categoryRepository.GetAllAsync(cancellationToken: cancellationToken);
            var existingProducts = await _productRepository.GetAllAsync(cancellationToken: cancellationToken);
            var selectedProductIds = new List<Guid>();

            foreach (var section in request.Sections)
            {
                if (string.IsNullOrWhiteSpace(section.CategoryName) || section.Dishes == null || section.Dishes.Count == 0)
                    continue;

                var category = await ResolveOrCreateCategoryAsync(existingCategories, section.CategoryName, cancellationToken);

                foreach (var dish in section.Dishes)
                {
                    if (string.IsNullOrWhiteSpace(dish.Name))
                        continue;

                    var normalizedDishName = WhatsAppMenuParser.NormalizeText(dish.Name);
                    var product = existingProducts.FirstOrDefault(p =>
                        p.CategoryId == category.Id &&
                        WhatsAppMenuParser.NormalizeText(p.Name) == normalizedDishName);

                    var icon = string.IsNullOrWhiteSpace(dish.Icon)
                        ? WhatsAppMenuParser.SuggestIcon(dish.Name, category.Name)
                        : dish.Icon;

                    if (product == null)
                    {
                        product = Product.Create(
                            dish.Name.Trim(),
                            dish.Description ?? string.Empty,
                            dish.ExtraPrice,
                            category.Id,
                            icon);
                        await _productRepository.AddAsync(product, cancellationToken);
                        existingProducts.Add(product);
                    }
                    else
                    {
                        product.UpdateDetails(
                            dish.Name.Trim(),
                            string.IsNullOrWhiteSpace(dish.Description) ? product.Description : dish.Description,
                            dish.ExtraPrice,
                            category.Id,
                            icon);
                        product.SetAvailability(true);
                        await _productRepository.UpdateAsync(product, cancellationToken);
                    }

                    selectedProductIds.Add(product.Id);
                }
            }

            if (selectedProductIds.Count == 0)
                throw new DomainException("El menú del día debe contener al menos un plato.");

            var dailyMenu = await _dailyMenuRepository.GetByDateAsync(targetDate, cancellationToken);
            if (dailyMenu == null)
            {
                dailyMenu = DailyMenu.Create(targetDate, request.BasePrice, request.Title, request.Notes, request.SourceText);
                dailyMenu.ReplaceItems(selectedProductIds);
                await _dailyMenuRepository.AddAsync(dailyMenu, cancellationToken);
            }
            else
            {
                dailyMenu.UpdateDetails(request.BasePrice, request.Title, request.Notes, request.SourceText);
                dailyMenu.ReplaceItems(selectedProductIds);
                await _dailyMenuRepository.UpdateAsync(dailyMenu, cancellationToken);
            }

            // Sincronizar disponibilidad global de productos cuando se publica el menú de hoy
            if (targetDate == today)
            {
                var activeSet = selectedProductIds.ToHashSet();
                foreach (var prod in existingProducts)
                {
                    var shouldBeAvailable = activeSet.Contains(prod.Id);
                    if (prod.IsAvailable != shouldBeAvailable)
                    {
                        prod.SetAvailability(shouldBeAvailable);
                        await _productRepository.UpdateAsync(prod, cancellationToken);
                    }
                }
            }

            await _dailyMenuRepository.SaveChangesAsync(cancellationToken);

            await _notificationService.NotifyDailyMenuUpdatedAsync(targetDate);

            var reloaded = await _dailyMenuRepository.GetByDateAsync(targetDate, cancellationToken)
                ?? dailyMenu;
            var allCategories = await _categoryRepository.GetAllAsync(cancellationToken: cancellationToken);

            return DailyMenuMapper.ToDto(reloaded, allCategories);
        }

        private async Task<MenuCategory> ResolveOrCreateCategoryAsync(
            List<MenuCategory> existingCategories,
            string categoryName,
            CancellationToken cancellationToken)
        {
            var normalized = WhatsAppMenuParser.NormalizeText(categoryName);
            var existing = existingCategories.FirstOrDefault(c =>
                WhatsAppMenuParser.NormalizeText(c.Name) == normalized);

            if (existing != null)
                return existing;

            var (icon, order, isRequired, usesBasePrice) = normalized switch
            {
                "entrada" => ("restaurant", 1, true, false),
                "principio" => ("skillet", 2, true, false),
                "proteina" => ("set_meal", 3, true, true),
                "bebida" => ("local_bar", 4, false, false),
                "adicional" => ("add_circle", 5, false, false),
                _ => ("restaurant_menu", existingCategories.Count + 1, false, false)
            };

            var created = MenuCategory.Create(
                categoryName.Trim(),
                icon,
                order,
                isRequired,
                allowsMultiple: normalized == "adicional",
                usesDailyBasePrice: usesBasePrice);

            await _categoryRepository.AddAsync(created, cancellationToken);
            existingCategories.Add(created);
            return created;
        }
    }
}
