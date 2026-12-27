using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Refacto.DotNet.Controllers.Database.Context;
using Refacto.DotNet.Controllers.Entities;
using Refacto.DotNet.Controllers.Services;

namespace Refacto.Dotnet.Controllers.Tests.Controllers
{
    [Collection("Sequential")]
    public class OrdersControllerIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;
        private readonly AppDbContext _context;
        private readonly Mock<INotificationService> _mockNotificationService;

        public OrdersControllerIntegrationTests(WebApplicationFactory<Program> factory)
        {
            _mockNotificationService = new Mock<INotificationService>();

            _factory = factory.WithWebHostBuilder(builder =>
            {
                _ = builder.ConfigureServices(services =>
                {
                    _ = services.AddSingleton(_mockNotificationService.Object);

                    ServiceDescriptor? descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                    if (descriptor != null)
                    {
                        _ = services.Remove(descriptor);
                    }

                    // Add ApplicationDbContext using an in-memory database for testing
                    _ = services.AddDbContext<AppDbContext>(options =>
                    {
                        _ = options.UseInMemoryDatabase($"InMemoryDbForTesting-{GetType()}");
                    });
                    _ = services.AddScoped((_sp) => _mockNotificationService.Object);


                    ServiceProvider sp = services.BuildServiceProvider();
                });
            });

            IServiceScope scope = _factory.Services.CreateScope();
            _context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            _context.Database.EnsureDeleted();
            _context.Database.EnsureCreated();
        }

        [Fact]
        public async Task ReturnsTheProcessedOrderId()
        {
            Order order = await SaveOrder(new Product { Type = "NORMAL", Name = "USB Cable", Available = 30, LeadTime = 15 });

            HttpResponseMessage response = await ProcessOrder(order.Id);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Dictionary<string, long>? body = await response.Content.ReadFromJsonAsync<Dictionary<string, long>>();
            Assert.Equal(new Dictionary<string, long> { ["id"] = order.Id }, body);
        }

        [Fact]
        public async Task UnknownOrderIsAServerError()
        {
            HttpResponseMessage response = await ProcessOrder(404);

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        }

        [Fact]
        public async Task EmptyOrderSucceeds()
        {
            Order order = await SaveOrder();

            HttpResponseMessage response = await ProcessOrder(order.Id);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            _mockNotificationService.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task ProcessesEachProductAccordingToItsType()
        {
            DateTime today = DateTime.Today;
            Order order = await SaveOrder(
                new Product { Type = "NORMAL", Name = "USB Cable", Available = 30, LeadTime = 15 },
                new Product { Type = "NORMAL", Name = "USB Dongle", Available = 0, LeadTime = 10 },
                new Product { Type = "NORMAL", Name = "Discontinued", Available = 0, LeadTime = 0 },
                new Product { Type = "EXPIRABLE", Name = "Butter", Available = 30, LeadTime = 15, ExpiryDate = today.AddDays(26) },
                new Product { Type = "EXPIRABLE", Name = "Milk", Available = 6, LeadTime = 90, ExpiryDate = today.AddDays(-2) },
                new Product { Type = "SEASONAL", Name = "Watermelon", Available = 30, LeadTime = 15, SeasonStartDate = today.AddDays(-2), SeasonEndDate = today.AddDays(58) },
                new Product { Type = "SEASONAL", Name = "Strawberry", Available = 0, LeadTime = 15, SeasonStartDate = today.AddDays(-2), SeasonEndDate = today.AddDays(58) },
                new Product { Type = "SEASONAL", Name = "Cherry", Available = 0, LeadTime = 90, SeasonStartDate = today.AddDays(-2), SeasonEndDate = today.AddDays(58) },
                new Product { Type = "SEASONAL", Name = "Grapes", Available = 30, LeadTime = 15, SeasonStartDate = today.AddDays(180), SeasonEndDate = today.AddDays(240) },
                new Product { Type = "UNKNOWN", Name = "Mystery", Available = 30, LeadTime = 15 });

            _ = (await ProcessOrder(order.Id)).EnsureSuccessStatusCode();

            Dictionary<string, int> expectedStock = new()
            {
                ["USB Cable"] = 29,
                ["USB Dongle"] = 0,
                ["Discontinued"] = 0,
                ["Butter"] = 29,
                ["Milk"] = 0,
                ["Watermelon"] = 29,
                ["Strawberry"] = 0,
                ["Cherry"] = 0,
                ["Grapes"] = 30,
                ["Mystery"] = 30,
            };
            Assert.Equal(expectedStock, await _context.Products.ToDictionaryAsync(p => p.Name!, p => p.Available));

            _mockNotificationService.Verify(n => n.SendDelayNotification(10, "USB Dongle"), Times.Once());
            _mockNotificationService.Verify(n => n.SendDelayNotification(15, "Strawberry"), Times.Once());
            _mockNotificationService.Verify(n => n.SendOutOfStockNotification("Cherry"), Times.Once());
            _mockNotificationService.Verify(n => n.SendOutOfStockNotification("Grapes"), Times.Once());
            _mockNotificationService.Verify(n => n.SendExpirationNotification("Milk", today.AddDays(-2)), Times.Once());
            _mockNotificationService.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task KeepsProductsAlreadyProcessedWhenALaterOneFails()
        {
            Order order = await SaveOrder(
                new Product { Type = "NORMAL", Name = "USB Cable", Available = 30, LeadTime = 15 },
                new Product { Type = "EXPIRABLE", Name = "No expiry date", Available = 30, LeadTime = 15 });

            HttpResponseMessage response = await ProcessOrder(order.Id);

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.Equal(29, (await _context.Products.SingleAsync(p => p.Name == "USB Cable")).Available);
        }

        private async Task<Order> SaveOrder(params Product[] products)
        {
            Order order = new() { Items = products.ToHashSet() };
            _ = _context.Orders.Add(order);
            _ = await _context.SaveChangesAsync();
            _context.ChangeTracker.Clear();
            return order;
        }

        private Task<HttpResponseMessage> ProcessOrder(long orderId)
        {
            return _factory.CreateClient().PostAsync($"/orders/{orderId}/processOrder", null);
        }
    }
}
