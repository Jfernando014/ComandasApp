using ComandasApp.Application.Common;
using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Application.Interfaces.Services;
using ComandasApp.Domain.Common.Exceptions;
using MediatR;

namespace ComandasApp.Application.Features.DailyMenus.Commands
{
    public record RemoveDishFromDailyMenuCommand(Guid ProductId, DateOnly? Date = null) : IRequest<bool>;

    public class RemoveDishFromDailyMenuCommandHandler : IRequestHandler<RemoveDishFromDailyMenuCommand, bool>
    {
        private readonly IDailyMenuRepository _dailyMenuRepository;
        private readonly IProductRepository _productRepository;
        private readonly IOrderNotificationService _notificationService;

        public RemoveDishFromDailyMenuCommandHandler(
            IDailyMenuRepository dailyMenuRepository,
            IProductRepository productRepository,
            IOrderNotificationService notificationService)
        {
            _dailyMenuRepository = dailyMenuRepository;
            _productRepository = productRepository;
            _notificationService = notificationService;
        }

        public async Task<bool> Handle(RemoveDishFromDailyMenuCommand request, CancellationToken cancellationToken)
        {
            var today = RestaurantClock.Today();
            var targetDate = request.Date ?? today;

            var dailyMenu = await _dailyMenuRepository.GetByDateAsync(targetDate, cancellationToken)
                ?? throw new DomainException("No existe un menú del día para la fecha indicada.");

            dailyMenu.RemoveItem(request.ProductId);
            await _dailyMenuRepository.UpdateAsync(dailyMenu, cancellationToken);

            var product = await _productRepository.GetByIdAsync(request.ProductId, cancellationToken);
            if (product != null && targetDate == today)
            {
                product.SetAvailability(false);
                await _productRepository.UpdateAsync(product, cancellationToken);
            }

            await _dailyMenuRepository.SaveChangesAsync(cancellationToken);
            await _notificationService.NotifyDailyMenuUpdatedAsync(targetDate);
            return true;
        }
    }
}
