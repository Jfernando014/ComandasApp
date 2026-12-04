using ComandasApp.Application.Common;
using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Application.Interfaces.Services;
using ComandasApp.Domain.Common.Exceptions;
using MediatR;

namespace ComandasApp.Application.Features.DailyMenus.Commands
{
    public record ToggleDailyMenuItemAvailabilityCommand(Guid ProductId, DateOnly? Date = null) : IRequest<bool>;

    public class ToggleDailyMenuItemAvailabilityCommandHandler
        : IRequestHandler<ToggleDailyMenuItemAvailabilityCommand, bool>
    {
        private readonly IDailyMenuRepository _dailyMenuRepository;
        private readonly IProductRepository _productRepository;
        private readonly IOrderNotificationService _notificationService;

        public ToggleDailyMenuItemAvailabilityCommandHandler(
            IDailyMenuRepository dailyMenuRepository,
            IProductRepository productRepository,
            IOrderNotificationService notificationService)
        {
            _dailyMenuRepository = dailyMenuRepository;
            _productRepository = productRepository;
            _notificationService = notificationService;
        }

        public async Task<bool> Handle(ToggleDailyMenuItemAvailabilityCommand request, CancellationToken cancellationToken)
        {
            var today = RestaurantClock.Today();
            var targetDate = request.Date ?? today;

            var dailyMenu = await _dailyMenuRepository.GetByDateAsync(targetDate, cancellationToken)
                ?? await _dailyMenuRepository.GetLatestAsync(cancellationToken)
                ?? throw new DomainException("No existe un menú del día publicado para actualizar.");

            var newAvailability = dailyMenu.ToggleItemAvailability(request.ProductId);
            await _dailyMenuRepository.UpdateAsync(dailyMenu, cancellationToken);

            var product = await _productRepository.GetByIdAsync(request.ProductId, cancellationToken);
            if (product != null && dailyMenu.Date == today)
            {
                product.SetAvailability(newAvailability);
                await _productRepository.UpdateAsync(product, cancellationToken);
            }

            await _dailyMenuRepository.SaveChangesAsync(cancellationToken);
            await _notificationService.NotifyDailyMenuUpdatedAsync(dailyMenu.Date);

            return newAvailability;
        }
    }
}
