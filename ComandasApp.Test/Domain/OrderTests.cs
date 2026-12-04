using ComandasApp.Domain.Common.Exceptions;
using ComandasApp.Domain.Entities;

namespace ComandasApp.Test.Domain
{
    public class OrderTests
    {
        [Fact]
        public void Create_WithEmptyTableNumber_ThrowsDomainException()
        {
            Assert.Throws<DomainException>(() => Order.Create("   "));
        }

        [Fact]
        public void Create_WithInvalidGuestCount_ThrowsDomainException()
        {
            Assert.Throws<DomainException>(() => Order.Create("5", guestCount: 0));
        }

        [Fact]
        public void ChangeStatus_ValidLifecycleTransitions_SetsTimestamps()
        {
            var order = Order.Create("3", "Mesa 3", guestCount: 2, orderNumber: 1001);

            order.ChangeStatus(OrderStatus.Preparing);
            Assert.Equal(OrderStatus.Preparing, order.Status);
            Assert.NotNull(order.StartedPreparingAt);

            order.ChangeStatus(OrderStatus.Ready);
            Assert.Equal(OrderStatus.Ready, order.Status);
            Assert.NotNull(order.ReadyAt);

            order.ChangeStatus(OrderStatus.Delivered);
            Assert.Equal(OrderStatus.Delivered, order.Status);
            Assert.NotNull(order.DeliveredAt);
        }

        [Theory]
        [InlineData(OrderStatus.Pending, OrderStatus.Ready)]
        [InlineData(OrderStatus.Pending, OrderStatus.Delivered)]
        public void ChangeStatus_InvalidTransition_ThrowsDomainException(OrderStatus initial, OrderStatus target)
        {
            var order = Order.Create("4");
            Assert.Equal(initial, order.Status);

            Assert.Throws<DomainException>(() => order.ChangeStatus(target));
        }

        [Fact]
        public void Cancel_FromPending_SetsCancelledAndTimestamp()
        {
            var order = Order.Create("2");

            order.Cancel();

            Assert.Equal(OrderStatus.Cancelled, order.Status);
            Assert.NotNull(order.CancelledAt);
        }

        [Fact]
        public void Cancel_FromReady_ThrowsDomainException()
        {
            var order = Order.Create("2");
            order.ChangeStatus(OrderStatus.Preparing);
            order.ChangeStatus(OrderStatus.Ready);

            Assert.Throws<DomainException>(() => order.Cancel());
        }

        [Fact]
        public void AddUpdateAndRemoveItems_UpdatesTotalAmountCorrectly()
        {
            var order = Order.Create("5", guestCount: 2);
            var sopaId = Guid.NewGuid();
            var carneId = Guid.NewGuid();

            order.AddItem(sopaId, 2, 0m, "Sin cilantro", plateNumber: 1);
            order.AddItem(carneId, 2, 15000m, plateNumber: 1);

            Assert.Equal(30000m, order.GetTotalAmount());

            var carneItem = order.Items.Single(i => i.ProductId == carneId);
            order.UpdateItemQuantity(carneItem.Id, 3);
            Assert.Equal(45000m, order.GetTotalAmount());

            order.RemoveItem(carneItem.Id);
            Assert.Equal(0m, order.GetTotalAmount());
            Assert.Single(order.Items);
        }

        [Fact]
        public void AddItem_WhenOrderIsReady_ThrowsDomainException()
        {
            var order = Order.Create("1");
            order.ChangeStatus(OrderStatus.Preparing);
            order.ChangeStatus(OrderStatus.Ready);

            Assert.Throws<DomainException>(() => order.AddItem(Guid.NewGuid(), 1, 15000m));
        }
    }
}
