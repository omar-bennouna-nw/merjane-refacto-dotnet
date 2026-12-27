using Refacto.DotNet.Controllers.Entities;

namespace Refacto.DotNet.Controllers.Services
{
    /// <summary>Stock and notification rules for one type of product.</summary>
    public interface IProductHandler
    {
        string ProductType { get; }

        void Process(Product product, DateTime now);
    }
}
