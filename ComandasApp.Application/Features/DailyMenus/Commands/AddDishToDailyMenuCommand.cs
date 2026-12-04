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
    public record AddDishToDailyMenuCommand(
        Guid CategoryId,
        string DishName,
        decimal ExtraPrice = 0m,
        string? Description = null,
        string? Icon = null,
        DateOnly? Date = null) : IRequest<DailyMenuDto>;

    public class AddDishToDailyMenuCommandHandler : IRequestHandler<AddDishToDailyMenuCommand, DailyMenuDto>
    {
        private readonly IDailyMenuRepository _dailyMenuRepository;
        private readonly IMenuCategoryRepository _categoryRepository;
        private readonly IProductRepository _productRepository;
        private readonly IOrderNotificationService _notificationService;

        public AddDishToDailyMenuCommandHandler(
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

        public async Task<DailyMenuDto> Handle(AddDishToDailyMenuCommand request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.DishName))
                throw new DomainException("El nombre del plato es obligatorio.");

            var category = await _categoryRepository.GetByIdAsync(request.CategoryId, cancellationToken)
                ?? throw new DomainException("La categoría seleccionada no existe.");

            var today = RestaurantClock.Today();
            var targetDate = request.Date ?? today;

            var existingProduct = await _productRepository.FindByNameAndCategoryAsync(
                request.DishName.Trim(),
                category.Id,
                cancellationToken);

            var suggestedIcon = string.IsNullOrWhiteSpace(request.Icon)
                ? WhatsAppMenuParser.SuggestIcon(request.DishName, category.Name)
                : request.Icon;

            Product product;
            if (existingProduct == null)
            {
                product = Product.Create(
                    request.DishName.Trim(),
                    request.Description ?? string.Empty,
                    request.ExtraPrice,
                    category.Id,
                    suggestedIcon);
                await _productRepository.AddAsync(product, cancellationToken);
            }
            else
            {
                existingProduct.UpdateDetails(
                    request.DishName.Trim(),
                    string.IsNullOrWhiteSpace(request.Description) ? existingProduct.Description : request.Description,
                    request.ExtraPrice,
                    category.Id,
                    suggestedIcon);
                existingProduct.SetAvailability(true);
                await _productRepository.UpdateAsync(existingProduct, cancellationToken);
                product = existingProduct;
            }

            var dailyMenu = await _dailyMenuRepository.GetByDateAsync(targetDate, cancellationToken);
            if (dailyMenu == null)
            {
                var latest = await _dailyMenuRepository.GetLatestAsync(cancellationToken);
                dailyMenu = DailyMenu.Create(targetDate, latest?.BasePrice ?? 15000m, latest?.Title, latest?.Notes);
                dailyMenu.AddItem(product.Id, isAvailable: true);
                await _dailyMenuRepository.AddAsync(dailyMenu, cancellationToken);
            }
            else
            {
                dailyMenu.AddItem(product.Id, isAvailable: true);
                await _dailyMenuRepository.UpdateAsync(dailyMenu, cancellationToken);
            }

            await _dailyMenuRepository.SaveChangesAsync(cancellationToken);
            await _notificationService.NotifyDailyMenuUpdatedAsync(targetDate);

            var reloaded = await _dailyMenuRepository.GetByDateAsync(targetDate, cancellationToken) ?? dailyMenu;
            var allCategories = await _categoryRepository.GetAllAsync(cancellationToken: cancellationToken);
            return DailyMenuMapper.ToDto(reloaded, allCategories);
        }
    }
}
