using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ComandasApp.Infrastructure.Persistence.Repositories
{
    public class TableRepository : ITableRepository
    {
        private readonly ComandasDbContext _context;

        public TableRepository(ComandasDbContext context)
        {
            _context = context;
        }

        public async Task<List<Table>> GetAllAsync(bool onlyActive = false, CancellationToken cancellationToken = default)
        {
            var query = _context.Tables.AsQueryable();
            if (onlyActive)
                query = query.Where(t => t.IsActive);

            return await query.OrderBy(t => t.Number).ToListAsync(cancellationToken);
        }

        public async Task<Table?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.Tables.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        }

        public async Task<Table?> GetByNumberAsync(int number, CancellationToken cancellationToken = default)
        {
            return await _context.Tables.FirstOrDefaultAsync(t => t.Number == number, cancellationToken);
        }

        public async Task<Table?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
        {
            var normalized = code.Trim().ToUpperInvariant();
            return await _context.Tables.FirstOrDefaultAsync(t => t.Code == normalized, cancellationToken);
        }

        public async Task AddAsync(Table table, CancellationToken cancellationToken = default)
        {
            await _context.Tables.AddAsync(table, cancellationToken);
        }

        public Task UpdateAsync(Table table, CancellationToken cancellationToken = default)
        {
            if (_context.Entry(table).State == EntityState.Detached)
            {
                _context.Tables.Update(table);
            }
            return Task.CompletedTask;
        }

        public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
