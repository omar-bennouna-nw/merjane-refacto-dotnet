using Moq;
using Refacto.DotNet.Controllers.Entities;
using Refacto.DotNet.Controllers.Services;
using Refacto.DotNet.Controllers.Services.Impl;

namespace Refacto.DotNet.Controllers.Tests.Services
{
    public class ExpirableProductHandlerTests
    {
        private static readonly DateTime Now = new(2024, 6, 15, 14, 0, 0);

        private readonly Mock<INotificationService> _notifications = new();

        [Theory]
        [InlineData("2024-07-11")]
        [InlineData("2024-06-16")]
        [InlineData("2024-06-15T10:00:00")] // earlier today: still sold until the end of the day
        public void NotExpiredAndInStock_IsSold(string expiryDate)
        {
            Product product = Process(expiryDate, available: 30);

            Assert.Equal(29, product.Available);
            _notifications.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData("2024-06-13")]
        [InlineData("2024-06-15")]
        public void Expired_IsUnavailableAndLosesItsStock(string expiryDate)
        {
            Product product = Process(expiryDate, available: 6);

            Assert.Equal(0, product.Available);
            VerifyOnlyExpirationNotified(expiryDate);
        }

        // Existing behaviour, kept as is: running out of stock is announced as an expiration.
        [Fact]
        public void OutOfStockButNotExpired_AnnouncesTheExpiration()
        {
            Product product = Process("2024-07-11", available: 0);

            Assert.Equal(0, product.Available);
            VerifyOnlyExpirationNotified("2024-07-11");
        }

        private Product Process(string expiryDate, int available)
        {
            Product product = new()
            {
                Type = "EXPIRABLE",
                Name = "Milk",
                Available = available,
                LeadTime = 15,
                ExpiryDate = DateTime.Parse(expiryDate),
            };
            new ExpirableProductHandler(_notifications.Object).Process(product, Now);
            return product;
        }

        private void VerifyOnlyExpirationNotified(string expiryDate)
        {
            _notifications.Verify(n => n.SendExpirationNotification("Milk", DateTime.Parse(expiryDate)), Times.Once());
            _notifications.VerifyNoOtherCalls();
        }
    }
}
