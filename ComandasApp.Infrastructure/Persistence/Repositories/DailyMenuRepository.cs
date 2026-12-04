using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ComandasApp.Infrastructure.Persistence.Repositories
{
    public class DailyMenuRepository : IDailyMenuRepository
    {
        private readonly ComandasDbContext _context;

        public DailyMenuRepository(ComandasDbContext context)
        {
            _context = context;
        }

        public async Task<DailyMenu?> GetByDateAsync(DateOnly date, CancellationToken cancellationToken = default)
        {
            return await _context.DailyMenus
                .Include(m => m.Items)
                    .ThenInclude(i => i.Product)
                        .ThenInclude(p => p.Category)
                .FirstOrDefaultAsync(m => m.Date == date, cancellationToken);
        }

        public async Task<DailyMenu?> GetLatestAsync(CancellationToken cancellationToken = default)
        {
            return await _context.DailyMenus
                .Include(m => m.Items)
                    .ThenInclude(i => i.Product)
                        .ThenInclude(p => p.Category)
                .OrderByDescending(m => m.Date)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task AddAsync(DailyMenu dailyMenu, CancellationToken cancellationToken = default)
        {
            await _context.DailyMenus.AddAsync(dailyMenu, cancellationToken);
        }

        public Task UpdateAsync(DailyMenu dailyMenu, CancellationToken cancellationToken = default)
        {
            if (_context.Entry(dailyMenu).State == EntityState.Detached)
            {
                _context.DailyMenus.Update(dailyMenu);
            }
            return Task.CompletedTask;
        }

        public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
