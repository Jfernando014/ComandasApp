using ComandasApp.Domain.Entities;

namespace ComandasApp.Application.Interfaces.Repositories
{
    public interface IMenuCategoryRepository
    {
        Task<List<MenuCategory>> GetAllAsync(bool onlyActive = false, CancellationToken cancellationToken = default);
        Task<MenuCategory?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<MenuCategory?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
        Task AddAsync(MenuCategory category, CancellationToken cancellationToken = default);
        Task UpdateAsync(MenuCategory category, CancellationToken cancellationToken = default);
        Task SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
