using System.Net;
using System.Net.Http.Json;
using ComandasApp.Contracts.Analytics;
using ComandasApp.Contracts.Menu;
using ComandasApp.Contracts.Orders;
using ComandasApp.Contracts.Tables;

namespace ComandasApp.Client.Services
{
    public record CreateOrderItemRequest(
        Guid ProductId,
        int Quantity,
        string? Notes = null,
        int? PlateNumber = null);

    public record CreateOrderRequest(
        string TableNumber,
        string? CustomerName,
        List<CreateOrderItemRequest> Items,
        Guid? TableId = null,
        int GuestCount = 1,
        string? Notes = null);

    public class ComandasApiService
    {
        private readonly GraphQlClientService _graphQl;
        private readonly HttpClient _http;

        public ComandasApiService(GraphQlClientService graphQl, HttpClient http)
        {
            _graphQl = graphQl;
            _http = http;
        }

        public async Task<List<TableDto>> GetTablesAsync(
            bool onlyActive = true,
            CancellationToken cancellationToken = default)
        {
            const string query = """
                query GetTables($onlyActive: Boolean!) {
                  tables(onlyActive: $onlyActive) {
                    id
                    number
                    code
                    capacity
                    isActive
                    status
                    activeOrderId
                    activeOrderNumber
                    guestCount
                    itemCount
                    totalAmount
                    orderCreatedAt
                  }
                }
                """;

            var data = await _graphQl.SendAsync<TablesQueryResponse>(
                query,
                new { onlyActive },
                cancellationToken);

            return data.Tables ?? new List<TableDto>();
        }

        public async Task<DailyMenuDto?> GetTodayMenuAsync(CancellationToken cancellationToken = default)
        {
            using var response = await _http.GetAsync("/api/daily-menu/today", cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<DailyMenuDto>(cancellationToken: cancellationToken);
        }

        public async Task<List<OrderDto>> GetActiveOrdersAsync(CancellationToken cancellationToken = default)
        {
            const string query = """
                query GetActiveOrders {
                  activeOrders {
                    id
                    orderNumber
                    tableId
                    tableNumber
                    customerName
                    guestCount
                    notes
                    status
                    createdAt
                    startedPreparingAt
                    readyAt
                    deliveredAt
                    cancelledAt
                    isPaid
                    totalAmount
                    payment {
                      id
                      orderId
                      amount
                      amountReceived
                      changeAmount
                      method
                      reference
                      paidAt
                    }
                    items {
                      id
                      productId
                      quantity
                      unitPrice
                      notes
                      plateNumber
                      product {
                        name
                        category {
                          name
                        }
                      }
                    }
                  }
                }
                """;

            var data = await _graphQl.SendAsync<ActiveOrdersQueryResponse>(
                query,
                variables: null,
                cancellationToken);

            return data.ActiveOrders?
                .Select(MapOrder)
                .OrderBy(o => o.CreatedAt)
                .ToList() ?? new List<OrderDto>();
        }

        public async Task<OrderDto?> GetOrderByIdAsync(Guid orderId, CancellationToken cancellationToken = default)
        {
            const string query = """
                query GetOrderById($id: UUID!) {
                  orderById(id: $id) {
                    id
                    orderNumber
                    tableId
                    tableNumber
                    customerName
                    guestCount
                    notes
                    status
                    createdAt
                    startedPreparingAt
                    readyAt
                    deliveredAt
                    cancelledAt
                    isPaid
                    totalAmount
                    payment {
                      id
                      orderId
                      amount
                      amountReceived
                      changeAmount
                      method
                      reference
                      paidAt
                    }
                    items {
                      id
                      productId
                      quantity
                      unitPrice
                      notes
                      plateNumber
                      product {
                        name
                        category {
                          name
                        }
                      }
                    }
                  }
                }
                """;

            var data = await _graphQl.SendAsync<OrderByIdQueryResponse>(
                query,
                new { id = orderId },
                cancellationToken);

            var raw = data.OrderById;
            return raw is null ? null : MapOrder(raw);
        }

        private static OrderDto MapOrder(RawOrder raw)
        {
            return new OrderDto
            {
                Id = raw.Id,
                OrderNumber = raw.OrderNumber,
                TableId = raw.TableId,
                TableNumber = raw.TableNumber,
                CustomerName = raw.CustomerName,
                GuestCount = raw.GuestCount,
                Notes = raw.Notes,
                Status = raw.Status,
                TotalAmount = raw.TotalAmount,
                CreatedAt = raw.CreatedAt.ToUniversalTime(),
                StartedPreparingAt = raw.StartedPreparingAt?.ToUniversalTime(),
                ReadyAt = raw.ReadyAt?.ToUniversalTime(),
                DeliveredAt = raw.DeliveredAt?.ToUniversalTime(),
                CancelledAt = raw.CancelledAt?.ToUniversalTime(),
                IsPaid = raw.IsPaid || raw.Payment != null,
                Payment = raw.Payment is null ? null : new PaymentDto
                {
                    Id = raw.Payment.Id,
                    OrderId = raw.Payment.OrderId,
                    Amount = raw.Payment.Amount,
                    AmountReceived = raw.Payment.AmountReceived,
                    ChangeAmount = raw.Payment.ChangeAmount,
                    Method = raw.Payment.Method,
                    MethodLabel = FormatPaymentMethodLabel(raw.Payment.Method),
                    Reference = raw.Payment.Reference,
                    PaidAt = raw.Payment.PaidAt.ToUniversalTime()
                },
                Items = raw.Items?.Select(i => new OrderItemDto
                {
                    Id = i.Id,
                    ProductId = i.ProductId,
                    ProductName = i.Product?.Name ?? "Producto",
                    CategoryName = i.Product?.Category?.Name,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    Notes = i.Notes,
                    PlateNumber = i.PlateNumber
                }).ToList() ?? new List<OrderItemDto>()
            };
        }

        public async Task<Guid> CreateOrderAsync(
            CreateOrderRequest request,
            CancellationToken cancellationToken = default)
        {
            const string mutation = """
                mutation CreateOrder($input: CreateOrderCommandInput!) {
                  createOrder(input: $input)
                }
                """;

            var input = new
            {
                tableNumber = request.TableNumber,
                customerName = request.CustomerName,
                tableId = request.TableId,
                guestCount = request.GuestCount,
                notes = request.Notes,
                items = request.Items.Select(i => new
                {
                    productId = i.ProductId,
                    quantity = i.Quantity,
                    unitPrice = (decimal?)null,
                    notes = i.Notes,
                    plateNumber = i.PlateNumber
                }).ToList()
            };

            var data = await _graphQl.SendAsync<CreateOrderMutationResponse>(
                mutation,
                new { input },
                cancellationToken);

            return data.CreateOrder;
        }

        public async Task<bool> AddItemsToOrderAsync(
            Guid orderId,
            List<CreateOrderItemRequest> items,
            int? additionalGuests = null,
            CancellationToken cancellationToken = default)
        {
            const string mutation = """
                mutation AddItemsToOrder($input: AddItemsToOrderCommandInput!) {
                  addItemsToOrder(input: $input)
                }
                """;

            var input = new
            {
                orderId,
                additionalGuests,
                items = items.Select(i => new
                {
                    productId = i.ProductId,
                    quantity = i.Quantity,
                    unitPrice = (decimal?)null,
                    notes = i.Notes,
                    plateNumber = i.PlateNumber
                }).ToList()
            };

            var data = await _graphQl.SendAsync<AddItemsMutationResponse>(
                mutation,
                new { input },
                cancellationToken);

            return data.AddItemsToOrder;
        }

        public async Task<bool> UpdateOrderStatusAsync(
            Guid orderId,
            string graphqlStatus,
            CancellationToken cancellationToken = default)
        {
            const string mutation = """
                mutation UpdateOrderStatus($orderId: UUID!, $newStatus: OrderStatus!) {
                  updateOrderStatus(orderId: $orderId, newStatus: $newStatus)
                }
                """;

            var data = await _graphQl.SendAsync<UpdateStatusMutationResponse>(
                mutation,
                new { orderId, newStatus = graphqlStatus },
                cancellationToken);

            return data.UpdateOrderStatus;
        }

        public async Task<bool> CancelOrderAsync(
            Guid orderId,
            CancellationToken cancellationToken = default)
        {
            const string mutation = """
                mutation CancelOrder($orderId: UUID!) {
                  cancelOrder(orderId: $orderId)
                }
                """;

            var data = await _graphQl.SendAsync<CancelOrderMutationResponse>(
                mutation,
                new { orderId },
                cancellationToken);

            return data.CancelOrder;
        }

        public async Task<bool> TransferOrderTableAsync(
            Guid orderId,
            Guid targetTableId,
            CancellationToken cancellationToken = default)
        {
            const string mutation = """
                mutation TransferOrderTable($orderId: UUID!, $targetTableId: UUID!) {
                  transferOrderTable(orderId: $orderId, targetTableId: $targetTableId)
                }
                """;

            var data = await _graphQl.SendAsync<TransferOrderTableMutationResponse>(
                mutation,
                new { orderId, targetTableId },
                cancellationToken);

            return data.TransferOrderTable;
        }

        public async Task<TableDto> CreateTableAsync(
            int number,
            int capacity = 4,
            string? code = null,
            CancellationToken cancellationToken = default)
        {
            const string mutation = """
                mutation CreateTable($input: CreateTableCommandInput!) {
                  createTable(input: $input) {
                    id
                    number
                    code
                    capacity
                    isActive
                    status
                  }
                }
                """;

            var data = await _graphQl.SendAsync<CreateTableMutationResponse>(
                mutation,
                new { input = new { number, capacity, code } },
                cancellationToken);

            return data.CreateTable!;
        }

        public async Task<TableDto> UpdateTableAsync(
            Guid tableId,
            int capacity,
            string? code = null,
            CancellationToken cancellationToken = default)
        {
            const string mutation = """
                mutation UpdateTable($input: UpdateTableCommandInput!) {
                  updateTable(input: $input) {
                    id
                    number
                    code
                    capacity
                    isActive
                    status
                  }
                }
                """;

            var data = await _graphQl.SendAsync<UpdateTableMutationResponse>(
                mutation,
                new { input = new { tableId, capacity, code } },
                cancellationToken);

            return data.UpdateTable!;
        }

        public async Task<bool> ToggleTableActiveAsync(
            Guid tableId,
            CancellationToken cancellationToken = default)
        {
            const string mutation = """
                mutation ToggleTableActive($tableId: UUID!) {
                  toggleTableActive(tableId: $tableId)
                }
                """;

            var data = await _graphQl.SendAsync<ToggleTableActiveMutationResponse>(
                mutation,
                new { tableId },
                cancellationToken);

            return data.ToggleTableActive;
        }

        public async Task<List<ProductDto>> GetProductsAsync(
            bool onlyAvailable = false,
            CancellationToken cancellationToken = default)
        {
            const string query = """
                query GetProducts($onlyAvailable: Boolean!) {
                  products(onlyAvailable: $onlyAvailable) {
                    id
                    categoryId
                    categoryName
                    name
                    description
                    icon
                    price
                    effectivePrice
                    isAvailable
                  }
                }
                """;

            var data = await _graphQl.SendAsync<ProductsQueryResponse>(
                query,
                new { onlyAvailable },
                cancellationToken);

            return data.Products ?? new List<ProductDto>();
        }

        public async Task<PaymentDto> PayAndCloseOrderAsync(
            Guid orderId,
            string graphqlPaymentMethod,
            decimal? amountReceived = null,
            string? reference = null,
            CancellationToken cancellationToken = default)
        {
            const string mutation = """
                mutation PayAndCloseOrder($input: PayAndCloseOrderCommandInput!) {
                  payAndCloseOrder(input: $input) {
                    id
                    orderId
                    amount
                    amountReceived
                    changeAmount
                    method
                    methodLabel
                    reference
                    paidAt
                  }
                }
                """;

            var input = new
            {
                orderId,
                method = graphqlPaymentMethod,
                amountReceived,
                reference
            };

            var data = await _graphQl.SendAsync<PayOrderMutationResponse>(
                mutation,
                new { input },
                cancellationToken);

            return data.PayAndCloseOrder!;
        }

        public async Task<OrderHistoryDayDto> GetOrderHistoryAsync(
            DateOnly? date = null,
            CancellationToken cancellationToken = default)
        {
            const string query = """
                query GetOrderHistory($date: Date) {
                  orderHistory(date: $date) {
                    date
                    totalOrders
                    paidOrders
                    cancelledOrders
                    totalRevenue
                    cashTotal
                    cardTotal
                    transferTotal
                    orders {
                      id
                      orderNumber
                      tableId
                      tableNumber
                      customerName
                      guestCount
                      notes
                      status
                      totalAmount
                      createdAt
                      deliveredAt
                      cancelledAt
                      isPaid
                      payment {
                        id
                        orderId
                        amount
                        amountReceived
                        changeAmount
                        method
                        methodLabel
                        reference
                        paidAt
                      }
                      items {
                        id
                        productId
                        productName
                        categoryName
                        quantity
                        unitPrice
                        notes
                        plateNumber
                      }
                    }
                  }
                }
                """;

            var data = await _graphQl.SendAsync<OrderHistoryQueryResponse>(
                query,
                new { date = date?.ToString("yyyy-MM-dd") },
                cancellationToken);

            return data.OrderHistory ?? new OrderHistoryDayDto();
        }

        public async Task<WeeklySalesStatsDto> GetWeeklySalesStatsAsync(
            DateOnly? referenceDate = null,
            CancellationToken cancellationToken = default)
        {
            const string query = """
                query GetWeeklySalesStats($referenceDate: Date) {
                  weeklySalesStats(referenceDate: $referenceDate) {
                    weekStart
                    weekEnd
                    totalOrders
                    totalRevenue
                    previousWeekOrders
                    previousWeekRevenue
                    ordersChangePercent
                    revenueChangePercent
                    peakHourWindow
                    peakStatusLabel
                    starDish {
                      productName
                      categoryName
                      unitsSold
                    }
                    dailySeries {
                      date
                      dayLabel
                      revenue
                      orderCount
                    }
                    paymentBreakdown {
                      method
                      methodLabel
                      orderCount
                      totalAmount
                    }
                  }
                }
                """;

            var data = await _graphQl.SendAsync<WeeklySalesStatsQueryResponse>(
                query,
                new { referenceDate = referenceDate?.ToString("yyyy-MM-dd") },
                cancellationToken);

            return data.WeeklySalesStats ?? new WeeklySalesStatsDto();
        }

        private static string FormatPaymentMethodLabel(string? method) => (method ?? string.Empty).ToUpperInvariant() switch
        {
            "CASH" => "Efectivo",
            "CARD" => "Tarjeta",
            "TRANSFER" => "Transferencia",
            _ => method ?? string.Empty
        };

        private class TablesQueryResponse
        {
            public List<TableDto>? Tables { get; set; }
        }

        private class ActiveOrdersQueryResponse
        {
            public List<RawOrder>? ActiveOrders { get; set; }
        }

        private class OrderByIdQueryResponse
        {
            public RawOrder? OrderById { get; set; }
        }

        private class RawOrder
        {
            public Guid Id { get; set; }
            public int OrderNumber { get; set; }
            public Guid? TableId { get; set; }
            public string TableNumber { get; set; } = string.Empty;
            public string? CustomerName { get; set; }
            public int GuestCount { get; set; }
            public string? Notes { get; set; }
            public string Status { get; set; } = string.Empty;
            public decimal TotalAmount { get; set; }
            public DateTime CreatedAt { get; set; }
            public DateTime? StartedPreparingAt { get; set; }
            public DateTime? ReadyAt { get; set; }
            public DateTime? DeliveredAt { get; set; }
            public DateTime? CancelledAt { get; set; }
            public bool IsPaid { get; set; }
            public RawPayment? Payment { get; set; }
            public List<RawOrderItem>? Items { get; set; }
        }

        private class RawPayment
        {
            public Guid Id { get; set; }
            public Guid OrderId { get; set; }
            public decimal Amount { get; set; }
            public decimal? AmountReceived { get; set; }
            public decimal ChangeAmount { get; set; }
            public string Method { get; set; } = string.Empty;
            public string? Reference { get; set; }
            public DateTime PaidAt { get; set; }
        }

        private class RawOrderItem
        {
            public Guid Id { get; set; }
            public Guid ProductId { get; set; }
            public int Quantity { get; set; }
            public decimal UnitPrice { get; set; }
            public string? Notes { get; set; }
            public int? PlateNumber { get; set; }
            public RawProduct? Product { get; set; }
        }

        private class RawProduct
        {
            public string Name { get; set; } = string.Empty;
            public RawCategory? Category { get; set; }
        }

        private class RawCategory
        {
            public string Name { get; set; } = string.Empty;
        }

        private class CreateOrderMutationResponse
        {
            public Guid CreateOrder { get; set; }
        }

        private class AddItemsMutationResponse
        {
            public bool AddItemsToOrder { get; set; }
        }

        private class UpdateStatusMutationResponse
        {
            public bool UpdateOrderStatus { get; set; }
        }

        private class CancelOrderMutationResponse
        {
            public bool CancelOrder { get; set; }
        }

        private class PayOrderMutationResponse
        {
            public PaymentDto? PayAndCloseOrder { get; set; }
        }

        private class OrderHistoryQueryResponse
        {
            public OrderHistoryDayDto? OrderHistory { get; set; }
        }

        private class WeeklySalesStatsQueryResponse
        {
            public WeeklySalesStatsDto? WeeklySalesStats { get; set; }
        }

        private class TransferOrderTableMutationResponse
        {
            public bool TransferOrderTable { get; set; }
        }

        private class CreateTableMutationResponse
        {
            public TableDto? CreateTable { get; set; }
        }

        private class UpdateTableMutationResponse
        {
            public TableDto? UpdateTable { get; set; }
        }

        private class ToggleTableActiveMutationResponse
        {
            public bool ToggleTableActive { get; set; }
        }

        private class ProductsQueryResponse
        {
            public List<ProductDto>? Products { get; set; }
        }
    }
}
