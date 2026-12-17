using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ComandasApp.Infrastructure.Persistence.Repositories
{
    public class StaffUserRepository : IStaffUserRepository
    {
        private readonly ComandasDbContext _context;

        public StaffUserRepository(ComandasDbContext context)
        {
            _context = context;
        }

        public async Task<List<StaffUser>> GetAllAsync(bool onlyActive = false, CancellationToken cancellationToken = default)
        {
            var query = _context.StaffUsers.AsQueryable();
            if (onlyActive)
                query = query.Where(u => u.IsActive);

            return await query
                .OrderBy(u => u.Role)
                .ThenBy(u => u.Name)
                .ToListAsync(cancellationToken);
        }

        public async Task<StaffUser?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.StaffUsers.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        }

        public async Task AddAsync(StaffUser staffUser, CancellationToken cancellationToken = default)
        {
            await _context.StaffUsers.AddAsync(staffUser, cancellationToken);
        }

        public Task UpdateAsync(StaffUser staffUser, CancellationToken cancellationToken = default)
        {
            if (_context.Entry(staffUser).State == EntityState.Detached)
            {
                _context.StaffUsers.Update(staffUser);
            }
            return Task.CompletedTask;
        }

        public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
