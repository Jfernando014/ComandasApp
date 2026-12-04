using ComandasApp.Application.Features.DailyMenus.Services;
using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Contracts.Menu;
using ComandasApp.Domain.Common.Exceptions;
using ComandasApp.Domain.Entities;
using MediatR;

namespace ComandasApp.Application.Features.Products.Commands
{
    public record CreateProductCommand(
        string Name,
        string? Description,
        decimal Price,
        Guid? CategoryId,
        string? Icon = null) : IRequest<ProductDto>;

    public class CreateProductCommandHandler : IRequestHandler<CreateProductCommand, ProductDto>
    {
        private readonly IProductRepository _productRepository;
        private readonly IMenuCategoryRepository _categoryRepository;

        public CreateProductCommandHandler(
            IProductRepository productRepository,
            IMenuCategoryRepository categoryRepository)
        {
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
        }

        public async Task<ProductDto> Handle(CreateProductCommand request, CancellationToken cancellationToken)
        {
            MenuCategory? category = null;
            if (request.CategoryId.HasValue)
            {
                category = await _categoryRepository.GetByIdAsync(request.CategoryId.Value, cancellationToken)
                    ?? throw new DomainException("La categoría especificada no existe.");
            }

            var icon = string.IsNullOrWhiteSpace(request.Icon)
                ? WhatsAppMenuParser.SuggestIcon(request.Name, category?.Name ?? string.Empty)
                : request.Icon;

            var product = Product.Create(
                request.Name,
                request.Description ?? string.Empty,
                request.Price,
                category?.Id,
                icon);

            await _productRepository.AddAsync(product, cancellationToken);
            await _productRepository.SaveChangesAsync(cancellationToken);

            return new ProductDto
            {
                Id = product.Id,
                CategoryId = product.CategoryId,
                CategoryName = category?.Name,
                Name = product.Name,
                Description = product.Description,
                Icon = product.Icon,
                Price = product.Price,
                EffectivePrice = product.Price,
                IsAvailable = product.IsAvailable
            };
        }
    }

    public record UpdateProductCommand(
        Guid ProductId,
        string Name,
        string? Description,
        decimal Price,
        Guid? CategoryId = null,
        string? Icon = null) : IRequest<ProductDto>;

    public class UpdateProductCommandHandler : IRequestHandler<UpdateProductCommand, ProductDto>
    {
        private readonly IProductRepository _productRepository;
        private readonly IMenuCategoryRepository _categoryRepository;

        public UpdateProductCommandHandler(
            IProductRepository productRepository,
            IMenuCategoryRepository categoryRepository)
        {
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
        }

        public async Task<ProductDto> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
        {
            var product = await _productRepository.GetByIdAsync(request.ProductId, cancellationToken)
                ?? throw new DomainException("Producto no encontrado.");

            MenuCategory? category = null;
            if (request.CategoryId.HasValue)
            {
                category = await _categoryRepository.GetByIdAsync(request.CategoryId.Value, cancellationToken)
                    ?? throw new DomainException("La categoría especificada no existe.");
            }

            product.UpdateDetails(
                request.Name,
                request.Description ?? string.Empty,
                request.Price,
                request.CategoryId,
                request.Icon);

            await _productRepository.UpdateAsync(product, cancellationToken);
            await _productRepository.SaveChangesAsync(cancellationToken);

            return new ProductDto
            {
                Id = product.Id,
                CategoryId = product.CategoryId,
                CategoryName = category?.Name ?? product.Category?.Name,
                Name = product.Name,
                Description = product.Description,
                Icon = product.Icon,
                Price = product.Price,
                EffectivePrice = product.Price,
                IsAvailable = product.IsAvailable
            };
        }
    }

    public record ToggleProductAvailabilityCommand(Guid ProductId) : IRequest<bool>;

    public class ToggleProductAvailabilityCommandHandler : IRequestHandler<ToggleProductAvailabilityCommand, bool>
    {
        private readonly IProductRepository _productRepository;

        public ToggleProductAvailabilityCommandHandler(IProductRepository productRepository)
        {
            _productRepository = productRepository;
        }

        public async Task<bool> Handle(ToggleProductAvailabilityCommand request, CancellationToken cancellationToken)
        {
            var product = await _productRepository.GetByIdAsync(request.ProductId, cancellationToken)
                ?? throw new DomainException("Producto no encontrado.");

            product.ToggleAvailability();
            await _productRepository.UpdateAsync(product, cancellationToken);
            await _productRepository.SaveChangesAsync(cancellationToken);

            return product.IsAvailable;
        }
    }
}
