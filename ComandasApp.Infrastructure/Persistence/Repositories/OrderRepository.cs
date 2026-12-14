using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ComandasApp.Infrastructure.Persistence.Repositories
{
    public class OrderRepository : IOrderRepository
    {
        private readonly ComandasDbContext _context;

        public OrderRepository(ComandasDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(Order order, CancellationToken cancellationToken = default)
        {
            await _context.Orders.AddAsync(order, cancellationToken);
        }

        public async Task<IEnumerable<Order>> GetAllActiveOrdersAsync(CancellationToken cancellationToken = default)
        {
            return await _context.Orders
                .Include(o => o.Table)
                .Include(o => o.Payment)
                .Include(o => o.Items)
                    .ThenInclude(i => i.Product)
                        .ThenInclude(p => p.Category)
                .Where(o => o.Status != OrderStatus.Delivered && o.Status != OrderStatus.Cancelled)
                .OrderBy(o => o.CreatedAt)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<Order>> GetOrdersByDateRangeAsync(
            DateTime utcStart,
            DateTime utcEnd,
            CancellationToken cancellationToken = default)
        {
            return await _context.Orders
                .Include(o => o.Table)
                .Include(o => o.Payment)
                .Include(o => o.Items)
                    .ThenInclude(i => i.Product)
                        .ThenInclude(p => p.Category)
                .Where(o => o.CreatedAt >= utcStart && o.CreatedAt < utcEnd)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync(cancellationToken);
        }

        public async Task<Order?> GetActiveOrderByTableIdAsync(Guid tableId, CancellationToken cancellationToken = default)
        {
            return await _context.Orders
                .Include(o => o.Table)
                .Include(o => o.Payment)
                .Include(o => o.Items)
                    .ThenInclude(i => i.Product)
                        .ThenInclude(p => p.Category)
                .Where(o => o.TableId == tableId && o.Status != OrderStatus.Delivered && o.Status != OrderStatus.Cancelled)
                .OrderByDescending(o => o.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.Orders
                .Include(o => o.Table)
                .Include(o => o.Payment)
                .Include(o => o.Items)
                    .ThenInclude(i => i.Product)
                        .ThenInclude(p => p.Category)
                .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
        }

        public async Task<int> GetNextOrderNumberAsync(CancellationToken cancellationToken = default)
        {
            var maxNumber = await _context.Orders
                .Select(o => (int?)o.OrderNumber)
                .MaxAsync(cancellationToken);

            return maxNumber is > 0 ? maxNumber.Value + 1 : 1001;
        }

        public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }

        public Task UpdateAsync(Order order, CancellationToken cancellationToken = default)
        {
            if (_context.Entry(order).State == EntityState.Detached)
            {
                _context.Orders.Update(order);
            }
            return Task.CompletedTask;
        }
    }
}
