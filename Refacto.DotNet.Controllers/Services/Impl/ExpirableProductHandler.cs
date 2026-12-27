using Refacto.DotNet.Controllers.Entities;

namespace Refacto.DotNet.Controllers.Services.Impl
{
    public class ExpirableProductHandler : IProductHandler
    {
        private readonly INotificationService _notificationService;

        public ExpirableProductHandler(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        public string ProductType => "EXPIRABLE";

        public void Process(Product product, DateTime now)
        {
            // Not written as "<=": a product without an expiry date must not be sold.
            bool isExpired = !(product.ExpiryDate > now.Date);

            if (!isExpired && product.Available > 0)
            {
                product.Available -= 1;
            }
            else
            {
                _notificationService.SendExpirationNotification(product.Name!, product.ExpiryDate!.Value);
                product.Available = 0;
            }
        }
    }
}
