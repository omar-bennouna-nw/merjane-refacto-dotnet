using Refacto.DotNet.Controllers.Entities;
using Refacto.DotNet.Controllers.Repositories;

namespace Refacto.DotNet.Controllers.Services.Impl
{
    public class OrderService : IOrderService
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IEnumerable<IProductHandler> _productHandlers;

        public OrderService(IOrderRepository orderRepository, IEnumerable<IProductHandler> productHandlers)
        {
            _orderRepository = orderRepository;
            _productHandlers = productHandlers;
        }

        public void ProcessOrder(long orderId)
        {
            Order order = _orderRepository.GetWithItems(orderId);
            DateTime now = DateTime.Now;

            foreach (Product product in order.Items)
            {
                // Products of an unknown type are left untouched.
                IProductHandler? handler = _productHandlers.SingleOrDefault(h => h.ProductType == product.Type);
                handler?.Process(product, now);

                // Saved one by one so that a failure does not undo the products already processed.
                _orderRepository.SaveChanges();
            }
        }
    }
}
