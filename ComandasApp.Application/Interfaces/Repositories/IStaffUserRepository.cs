using ComandasApp.Domain.Entities;

namespace ComandasApp.Application.Interfaces.Repositories
{
    public interface IStaffUserRepository
    {
        Task<List<StaffUser>> GetAllAsync(bool onlyActive = false, CancellationToken cancellationToken = default);
        Task<StaffUser?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task AddAsync(StaffUser staffUser, CancellationToken cancellationToken = default);
        Task UpdateAsync(StaffUser staffUser, CancellationToken cancellationToken = default);
        Task SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
