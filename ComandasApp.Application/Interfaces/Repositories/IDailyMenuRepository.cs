using ComandasApp.Domain.Entities;

namespace ComandasApp.Application.Interfaces.Repositories
{
    public interface IDailyMenuRepository
    {
        Task<DailyMenu?> GetByDateAsync(DateOnly date, CancellationToken cancellationToken = default);
        Task<DailyMenu?> GetLatestAsync(CancellationToken cancellationToken = default);
        Task AddAsync(DailyMenu dailyMenu, CancellationToken cancellationToken = default);
        Task UpdateAsync(DailyMenu dailyMenu, CancellationToken cancellationToken = default);
        Task SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
