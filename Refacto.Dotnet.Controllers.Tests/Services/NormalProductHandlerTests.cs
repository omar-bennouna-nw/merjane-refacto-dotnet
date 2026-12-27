using Moq;
using Refacto.DotNet.Controllers.Entities;
using Refacto.DotNet.Controllers.Services;
using Refacto.DotNet.Controllers.Services.Impl;

namespace Refacto.DotNet.Controllers.Tests.Services
{
    public class NormalProductHandlerTests
    {
        private readonly Mock<INotificationService> _notifications = new();

        [Theory]
        [InlineData(30, 29)]
        [InlineData(1, 0)]
        public void InStock_IsSold(int available, int expectedAvailable)
        {
            Product product = Process(available, leadTime: 15);

            Assert.Equal(expectedAvailable, product.Available);
            _notifications.VerifyNoOtherCalls();
        }

        [Fact]
        public void OutOfStock_AnnouncesTheDelay()
        {
            Product product = Process(available: 0, leadTime: 15);

            Assert.Equal(0, product.Available);
            Assert.Equal(15, product.LeadTime);
            _notifications.Verify(n => n.SendDelayNotification(15, "RJ45 Cable"), Times.Once());
            _notifications.VerifyNoOtherCalls();
        }

        [Fact]
        public void OutOfStockWithoutLeadTime_AnnouncesNothing()
        {
            Product product = Process(available: 0, leadTime: 0);

            Assert.Equal(0, product.Available);
            _notifications.VerifyNoOtherCalls();
        }

        private Product Process(int available, int leadTime)
        {
            Product product = new() { Type = "NORMAL", Name = "RJ45 Cable", Available = available, LeadTime = leadTime };
            new NormalProductHandler(_notifications.Object).Process(product, new DateTime(2024, 6, 15));
            return product;
        }
    }
}
