using Refacto.DotNet.Controllers.Entities;

namespace Refacto.DotNet.Controllers.Services.Impl
{
    public class NormalProductHandler : IProductHandler
    {
        private readonly INotificationService _notificationService;

        public NormalProductHandler(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        public string ProductType => "NORMAL";

        public void Process(Product product, DateTime now)
        {
            if (product.Available > 0)
            {
                product.Available -= 1;
            }
            else if (product.LeadTime > 0)
            {
                _notificationService.SendDelayNotification(product.LeadTime, product.Name!);
            }
        }
    }
}
