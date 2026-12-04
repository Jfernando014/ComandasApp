using ComandasApp.Application.Common;
using ComandasApp.Application.Features.DailyMenus.Services;
using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Application.Interfaces.Services;
using ComandasApp.Contracts.Menu;
using ComandasApp.Domain.Entities;
using MediatR;

namespace ComandasApp.Application.Features.DailyMenus.Commands
{
    public record UpdateDailyMenuDetailsCommand(
        decimal BasePrice,
        string? Title = null,
        string? Notes = null,
        DateOnly? Date = null) : IRequest<DailyMenuDto>;

    public class UpdateDailyMenuDetailsCommandHandler : IRequestHandler<UpdateDailyMenuDetailsCommand, DailyMenuDto>
    {
        private readonly IDailyMenuRepository _dailyMenuRepository;
        private readonly IMenuCategoryRepository _categoryRepository;
        private readonly IOrderNotificationService _notificationService;

        public UpdateDailyMenuDetailsCommandHandler(
            IDailyMenuRepository dailyMenuRepository,
            IMenuCategoryRepository categoryRepository,
            IOrderNotificationService notificationService)
        {
            _dailyMenuRepository = dailyMenuRepository;
            _categoryRepository = categoryRepository;
            _notificationService = notificationService;
        }

        public async Task<DailyMenuDto> Handle(UpdateDailyMenuDetailsCommand request, CancellationToken cancellationToken)
        {
            var targetDate = request.Date ?? RestaurantClock.Today();
            var dailyMenu = await _dailyMenuRepository.GetByDateAsync(targetDate, cancellationToken);

            if (dailyMenu == null)
            {
                dailyMenu = DailyMenu.Create(targetDate, request.BasePrice, request.Title, request.Notes);
                await _dailyMenuRepository.AddAsync(dailyMenu, cancellationToken);
            }
            else
            {
                dailyMenu.UpdateDetails(request.BasePrice, request.Title, request.Notes);
                await _dailyMenuRepository.UpdateAsync(dailyMenu, cancellationToken);
            }

            await _dailyMenuRepository.SaveChangesAsync(cancellationToken);
            await _notificationService.NotifyDailyMenuUpdatedAsync(targetDate);

            var reloaded = await _dailyMenuRepository.GetByDateAsync(targetDate, cancellationToken) ?? dailyMenu;
            var allCategories = await _categoryRepository.GetAllAsync(cancellationToken: cancellationToken);
            return DailyMenuMapper.ToDto(reloaded, allCategories);
        }
    }
}
