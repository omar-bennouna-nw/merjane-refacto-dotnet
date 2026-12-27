using Refacto.DotNet.Controllers.Entities;

namespace Refacto.DotNet.Controllers.Repositories
{
    public interface IOrderRepository
    {
        /// <summary>Loads an order with its products. Throws if the order does not exist.</summary>
        Order GetWithItems(long orderId);

        void SaveChanges();
    }
}
