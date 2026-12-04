using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ComandasApp.Infrastructure.Persistence.Repositories
{
    public class MenuCategoryRepository : IMenuCategoryRepository
    {
        private readonly ComandasDbContext _context;

        public MenuCategoryRepository(ComandasDbContext context)
        {
            _context = context;
        }

        public async Task<List<MenuCategory>> GetAllAsync(bool onlyActive = false, CancellationToken cancellationToken = default)
        {
            var query = _context.MenuCategories.AsQueryable();
            if (onlyActive)
                query = query.Where(c => c.IsActive);

            return await query
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.Name)
                .ToListAsync(cancellationToken);
        }

        public async Task<MenuCategory?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.MenuCategories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        }

        public async Task<MenuCategory?> GetByNameAsync(string name, CancellationToken cancellationToken = default)
        {
            var trimmed = name.Trim();
            return await _context.MenuCategories
                .FirstOrDefaultAsync(c => EF.Functions.ILike(c.Name, trimmed), cancellationToken);
        }

        public async Task AddAsync(MenuCategory category, CancellationToken cancellationToken = default)
        {
            await _context.MenuCategories.AddAsync(category, cancellationToken);
        }

        public Task UpdateAsync(MenuCategory category, CancellationToken cancellationToken = default)
        {
            if (_context.Entry(category).State == EntityState.Detached)
            {
                _context.MenuCategories.Update(category);
            }
            return Task.CompletedTask;
        }

        public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
