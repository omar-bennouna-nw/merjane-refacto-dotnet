using Moq;
using Refacto.DotNet.Controllers.Entities;
using Refacto.DotNet.Controllers.Services;
using Refacto.DotNet.Controllers.Services.Impl;

namespace Refacto.DotNet.Controllers.Tests.Services
{
    public class SeasonalProductHandlerTests
    {
        private static readonly DateTime SeasonStart = new(2024, 6, 1);
        private static readonly DateTime SeasonEnd = new(2024, 8, 31);

        private readonly Mock<INotificationService> _notifications = new();

        [Theory]
        [InlineData("2024-06-02")]
        [InlineData("2024-07-15")]
        [InlineData("2024-08-30")]
        public void InSeasonAndInStock_IsSold(string now)
        {
            Product product = Process(now, available: 30, leadTime: 15);

            Assert.Equal(29, product.Available);
            _notifications.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData("2024-07-15", 15)]
        [InlineData("2024-08-21", 10)] // restocked exactly when the season ends
        public void OutOfStockAndRestockedDuringTheSeason_AnnouncesTheDelay(string now, int leadTime)
        {
            Product product = Process(now, available: 0, leadTime);

            Assert.Equal(0, product.Available);
            VerifyOnlyDelayNotified(leadTime);
        }

        [Fact]
        public void OutOfStockAndRestockedAfterTheSeason_IsUnavailable()
        {
            Product product = Process("2024-08-22", available: 0, leadTime: 10);

            Assert.Equal(0, product.Available);
            VerifyOnlyOutOfStockNotified();
        }

        [Fact]
        public void BeforeTheSeason_IsUnavailableButKeepsItsStock()
        {
            Product product = Process("2024-05-01", available: 30, leadTime: 15);

            Assert.Equal(30, product.Available);
            VerifyOnlyOutOfStockNotified();
        }

        [Fact]
        public void BeforeTheSeasonAndRestockedAfterIt_LosesItsStock()
        {
            Product product = Process("2024-05-01", available: 30, leadTime: 200);

            Assert.Equal(0, product.Available);
            VerifyOnlyOutOfStockNotified();
        }

        [Fact]
        public void AfterTheSeason_IsUnavailableAndLosesItsStock()
        {
            Product product = Process("2024-09-15", available: 30, leadTime: 15);

            Assert.Equal(0, product.Available);
            VerifyOnlyOutOfStockNotified();
        }

        // Existing behaviour, kept as is: the first day of the season is not yet open for sale.
        [Fact]
        public void FirstDayOfTheSeason_AnnouncesTheDelayEvenInStock()
        {
            Product product = Process("2024-06-01", available: 30, leadTime: 15);

            Assert.Equal(30, product.Available);
            VerifyOnlyDelayNotified(15);
        }

        private Product Process(string now, int available, int leadTime)
        {
            Product product = new()
            {
                Type = "SEASONAL",
                Name = "Watermelon",
                Available = available,
                LeadTime = leadTime,
                SeasonStartDate = SeasonStart,
                SeasonEndDate = SeasonEnd,
            };
            new SeasonalProductHandler(_notifications.Object).Process(product, DateTime.Parse(now));
            return product;
        }

        private void VerifyOnlyDelayNotified(int leadTime)
        {
            _notifications.Verify(n => n.SendDelayNotification(leadTime, "Watermelon"), Times.Once());
            _notifications.VerifyNoOtherCalls();
        }

        private void VerifyOnlyOutOfStockNotified()
        {
            _notifications.Verify(n => n.SendOutOfStockNotification("Watermelon"), Times.Once());
            _notifications.VerifyNoOtherCalls();
        }
    }
}
