using ComandasApp.Application.Common;
using ComandasApp.Application.Features.DailyMenus.Services;
using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Contracts.Menu;
using MediatR;

namespace ComandasApp.Application.Features.DailyMenus.Queries
{
    public record GetDailyMenuQuery(DateOnly? Date = null, bool FallbackToLatest = true) : IRequest<DailyMenuDto?>;

    public class GetDailyMenuQueryHandler : IRequestHandler<GetDailyMenuQuery, DailyMenuDto?>
    {
        private readonly IDailyMenuRepository _dailyMenuRepository;
        private readonly IMenuCategoryRepository _categoryRepository;

        public GetDailyMenuQueryHandler(
            IDailyMenuRepository dailyMenuRepository,
            IMenuCategoryRepository categoryRepository)
        {
            _dailyMenuRepository = dailyMenuRepository;
            _categoryRepository = categoryRepository;
        }

        public async Task<DailyMenuDto?> Handle(GetDailyMenuQuery request, CancellationToken cancellationToken)
        {
            var targetDate = request.Date ?? RestaurantClock.Today();
            var dailyMenu = await _dailyMenuRepository.GetByDateAsync(targetDate, cancellationToken);

            if (dailyMenu == null && request.FallbackToLatest)
            {
                dailyMenu = await _dailyMenuRepository.GetLatestAsync(cancellationToken);
            }

            if (dailyMenu == null)
                return null;

            var categories = await _categoryRepository.GetAllAsync(onlyActive: true, cancellationToken);
            return DailyMenuMapper.ToDto(dailyMenu, categories);
        }
    }

    public record GetDailyMenuWhatsAppTextQuery(DateOnly? Date = null) : IRequest<WhatsAppMenuMessageDto?>;

    public class GetDailyMenuWhatsAppTextQueryHandler
        : IRequestHandler<GetDailyMenuWhatsAppTextQuery, WhatsAppMenuMessageDto?>
    {
        private readonly IMediator _mediator;

        public GetDailyMenuWhatsAppTextQueryHandler(IMediator mediator)
        {
            _mediator = mediator;
        }

        public async Task<WhatsAppMenuMessageDto?> Handle(
            GetDailyMenuWhatsAppTextQuery request,
            CancellationToken cancellationToken)
        {
            var menu = await _mediator.Send(new GetDailyMenuQuery(request.Date, FallbackToLatest: true), cancellationToken);
            if (menu == null)
                return null;

            return WhatsAppMenuFormatter.Format(menu);
        }
    }
}
