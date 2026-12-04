using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Contracts.Tables;
using ComandasApp.Domain.Entities;
using MediatR;

namespace ComandasApp.Application.Features.Tables.Queries
{
    public record GetTablesQuery(bool OnlyActive = true, int DelayThresholdMinutes = 15) : IRequest<List<TableDto>>;

    public class GetTablesQueryHandler : IRequestHandler<GetTablesQuery, List<TableDto>>
    {
        private readonly ITableRepository _tableRepository;
        private readonly IOrderRepository _orderRepository;

        public GetTablesQueryHandler(ITableRepository tableRepository, IOrderRepository orderRepository)
        {
            _tableRepository = tableRepository;
            _orderRepository = orderRepository;
        }

        public async Task<List<TableDto>> Handle(GetTablesQuery request, CancellationToken cancellationToken)
        {
            var tables = await _tableRepository.GetAllAsync(request.OnlyActive, cancellationToken);
            var activeOrders = (await _orderRepository.GetAllActiveOrdersAsync(cancellationToken)).ToList();
            var now = DateTime.UtcNow;

            var result = new List<TableDto>(tables.Count);

            foreach (var table in tables.OrderBy(t => t.Number))
            {
                var tableOrder = activeOrders.FirstOrDefault(o =>
                    o.TableId == table.Id ||
                    string.Equals(o.TableNumber, table.Number.ToString(), StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(o.TableNumber, table.Code, StringComparison.OrdinalIgnoreCase));

                if (tableOrder == null)
                {
                    result.Add(new TableDto
                    {
                        Id = table.Id,
                        Number = table.Number,
                        Code = table.Code,
                        Capacity = table.Capacity,
                        IsActive = table.IsActive,
                        Status = "Libre"
                    });
                    continue;
                }

                var elapsedMinutes = (now - tableOrder.CreatedAt).TotalMinutes;
                var visualStatus = tableOrder.Status switch
                {
                    OrderStatus.Ready => "Listo",
                    OrderStatus.Pending or OrderStatus.Preparing when elapsedMinutes >= request.DelayThresholdMinutes => "Demora",
                    OrderStatus.Preparing => "Espera",
                    OrderStatus.Pending => "Pidiendo",
                    _ => "Libre"
                };

                result.Add(new TableDto
                {
                    Id = table.Id,
                    Number = table.Number,
                    Code = table.Code,
                    Capacity = table.Capacity,
                    IsActive = table.IsActive,
                    Status = visualStatus,
                    ActiveOrderId = tableOrder.Id,
                    ActiveOrderNumber = tableOrder.OrderNumber,
                    GuestCount = tableOrder.GuestCount,
                    ItemCount = tableOrder.Items.Sum(i => i.Quantity),
                    TotalAmount = tableOrder.GetTotalAmount(),
                    OrderCreatedAt = tableOrder.CreatedAt
                });
            }

            return result;
        }
    }
}
