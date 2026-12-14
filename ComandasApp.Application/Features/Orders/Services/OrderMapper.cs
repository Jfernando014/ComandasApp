using ComandasApp.Contracts.Orders;
using ComandasApp.Domain.Entities;

namespace ComandasApp.Application.Features.Orders.Services
{
    public static class OrderMapper
    {
        public static OrderDto ToDto(Order order)
        {
            return new OrderDto
            {
                Id = order.Id,
                OrderNumber = order.OrderNumber,
                TableId = order.TableId,
                TableNumber = order.TableNumber,
                CustomerName = order.CustomerName,
                GuestCount = order.GuestCount,
                Notes = order.Notes,
                Status = order.Status.ToString(),
                TotalAmount = order.GetTotalAmount(),
                CreatedAt = order.CreatedAt,
                StartedPreparingAt = order.StartedPreparingAt,
                ReadyAt = order.ReadyAt,
                DeliveredAt = order.DeliveredAt,
                CancelledAt = order.CancelledAt,
                IsPaid = order.IsPaid,
                Payment = order.Payment != null ? ToPaymentDto(order.Payment) : null,
                Items = order.Items.Select(i => new OrderItemDto
                {
                    Id = i.Id,
                    ProductId = i.ProductId,
                    ProductName = i.Product?.Name ?? "Producto",
                    CategoryName = i.Product?.Category?.Name,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    Notes = i.Notes,
                    PlateNumber = i.PlateNumber
                }).ToList()
            };
        }

        public static PaymentDto ToPaymentDto(Payment payment)
        {
            return new PaymentDto
            {
                Id = payment.Id,
                OrderId = payment.OrderId,
                Amount = payment.Amount,
                AmountReceived = payment.AmountReceived,
                ChangeAmount = payment.ChangeAmount,
                Method = payment.Method.ToString(),
                MethodLabel = GetPaymentMethodLabel(payment.Method),
                Reference = payment.Reference,
                PaidAt = payment.PaidAt
            };
        }

        public static string GetPaymentMethodLabel(PaymentMethod method) => method switch
        {
            PaymentMethod.Cash => "Efectivo",
            PaymentMethod.Card => "Tarjeta",
            PaymentMethod.Transfer => "Transferencia",
            _ => method.ToString()
        };
    }
}
