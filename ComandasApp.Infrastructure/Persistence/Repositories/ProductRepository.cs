using ComandasApp.Application.Features.DailyMenus.Services;
using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ComandasApp.Infrastructure.Persistence.Repositories
{
    public class ProductRepository : IProductRepository
    {
        private readonly ComandasDbContext _context;

        public ProductRepository(ComandasDbContext context)
        {
            _context = context;
        }

        public async Task<List<Product>> GetAllAsync(bool onlyAvailable = false, CancellationToken cancellationToken = default)
        {
            var query = _context.Products
                .Include(p => p.Category)
                .AsQueryable();

            if (onlyAvailable)
                query = query.Where(p => p.IsAvailable);

            return await query
                .OrderBy(p => p.Category != null ? p.Category.DisplayOrder : 999)
                .ThenBy(p => p.Name)
                .ToListAsync(cancellationToken);
        }

        public async Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        }

        public async Task<List<Product>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
        {
            var idList = ids.Distinct().ToList();
            if (idList.Count == 0)
                return new List<Product>();

            return await _context.Products
                .Include(p => p.Category)
                .Where(p => idList.Contains(p.Id))
                .ToListAsync(cancellationToken);
        }

        public async Task<Product?> FindByNameAndCategoryAsync(
            string name,
            Guid? categoryId,
            CancellationToken cancellationToken = default)
        {
            var normalizedTarget = WhatsAppMenuParser.NormalizeText(name);
            var candidates = await _context.Products
                .Include(p => p.Category)
                .Where(p => p.CategoryId == categoryId)
                .ToListAsync(cancellationToken);

            return candidates.FirstOrDefault(p =>
                WhatsAppMenuParser.NormalizeText(p.Name) == normalizedTarget);
        }

        public async Task AddAsync(Product product, CancellationToken cancellationToken = default)
        {
            await _context.Products.AddAsync(product, cancellationToken);
        }

        public Task UpdateAsync(Product product, CancellationToken cancellationToken = default)
        {
            if (_context.Entry(product).State == EntityState.Detached)
            {
                _context.Products.Update(product);
            }
            return Task.CompletedTask;
        }

        public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
