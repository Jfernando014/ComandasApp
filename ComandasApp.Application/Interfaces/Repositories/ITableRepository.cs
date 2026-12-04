using ComandasApp.Domain.Entities;

namespace ComandasApp.Application.Interfaces.Repositories
{
    public interface ITableRepository
    {
        Task<List<Table>> GetAllAsync(bool onlyActive = false, CancellationToken cancellationToken = default);
        Task<Table?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<Table?> GetByNumberAsync(int number, CancellationToken cancellationToken = default);
        Task<Table?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
        Task AddAsync(Table table, CancellationToken cancellationToken = default);
        Task UpdateAsync(Table table, CancellationToken cancellationToken = default);
        Task SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
