using Refacto.DotNet.Controllers.Entities;

namespace Refacto.DotNet.Controllers.Services.Impl
{
    public class SeasonalProductHandler : IProductHandler
    {
        private readonly INotificationService _notificationService;

        public SeasonalProductHandler(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        public string ProductType => "SEASONAL";

        public void Process(Product product, DateTime now)
        {
            // Existing behaviour, kept as is: a season starting or ending at midnight excludes that day.
            bool isInSeason = now.Date > product.SeasonStartDate && now.Date < product.SeasonEndDate;
            bool isRestockedAfterSeason = now.AddDays(product.LeadTime) > product.SeasonEndDate;
            bool isBeforeSeason = now < product.SeasonStartDate;

            if (isInSeason && product.Available > 0)
            {
                product.Available -= 1;
            }
            else if (isRestockedAfterSeason)
            {
                _notificationService.SendOutOfStockNotification(product.Name!);
                product.Available = 0;
            }
            else if (isBeforeSeason)
            {
                // The stock is kept for the coming season.
                _notificationService.SendOutOfStockNotification(product.Name!);
            }
            else
            {
                _notificationService.SendDelayNotification(product.LeadTime, product.Name!);
            }
        }
    }
}
