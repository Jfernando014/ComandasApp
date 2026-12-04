using ComandasApp.Application.Common;
using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Contracts.Menu;
using MediatR;

namespace ComandasApp.Application.Features.Products.Queries
{
    public record GetProductsQuery(bool OnlyAvailable = false) : IRequest<List<ProductDto>>;

    public class GetProductsQueryHandler : IRequestHandler<GetProductsQuery, List<ProductDto>>
    {
        private readonly IProductRepository _productRepository;
        private readonly IDailyMenuRepository _dailyMenuRepository;

        public GetProductsQueryHandler(
            IProductRepository productRepository,
            IDailyMenuRepository dailyMenuRepository)
        {
            _productRepository = productRepository;
            _dailyMenuRepository = dailyMenuRepository;
        }

        public async Task<List<ProductDto>> Handle(GetProductsQuery request, CancellationToken cancellationToken)
        {
            var products = await _productRepository.GetAllAsync(request.OnlyAvailable, cancellationToken);
            var todayMenu = await _dailyMenuRepository.GetByDateAsync(RestaurantClock.Today(), cancellationToken)
                ?? await _dailyMenuRepository.GetLatestAsync(cancellationToken);
            var basePrice = todayMenu?.BasePrice ?? 0m;

            return products
                .OrderBy(p => p.Category?.DisplayOrder ?? 999)
                .ThenBy(p => p.Name)
                .Select(p => new ProductDto
                {
                    Id = p.Id,
                    CategoryId = p.CategoryId,
                    CategoryName = p.Category?.Name,
                    Name = p.Name,
                    Description = p.Description,
                    Icon = p.Icon,
                    Price = p.Price,
                    EffectivePrice = p.Category?.UsesDailyBasePrice == true ? basePrice + p.Price : p.Price,
                    IsAvailable = p.IsAvailable
                })
                .ToList();
        }
    }

    public record GetMenuCategoriesQuery(bool OnlyActive = true) : IRequest<List<MenuCategoryDto>>;

    public class GetMenuCategoriesQueryHandler : IRequestHandler<GetMenuCategoriesQuery, List<MenuCategoryDto>>
    {
        private readonly IMenuCategoryRepository _categoryRepository;

        public GetMenuCategoriesQueryHandler(IMenuCategoryRepository categoryRepository)
        {
            _categoryRepository = categoryRepository;
        }

        public async Task<List<MenuCategoryDto>> Handle(GetMenuCategoriesQuery request, CancellationToken cancellationToken)
        {
            var categories = await _categoryRepository.GetAllAsync(request.OnlyActive, cancellationToken);

            return categories
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.Name)
                .Select(c => new MenuCategoryDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Icon = c.Icon,
                    DisplayOrder = c.DisplayOrder,
                    IsRequired = c.IsRequired,
                    AllowsMultiple = c.AllowsMultiple,
                    UsesDailyBasePrice = c.UsesDailyBasePrice,
                    IsActive = c.IsActive
                })
                .ToList();
        }
    }
}
