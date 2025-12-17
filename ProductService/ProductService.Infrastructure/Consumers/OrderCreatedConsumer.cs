using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ProductService.Infrastructure.Data;
using Shared.Events;

namespace ProductService.Infrastructure.Consumers;

public class OrderCreatedConsumer : IConsumer<OrderCreatedEvent>
{
    private readonly ProductDbContext _context;
    private readonly ILogger<OrderCreatedConsumer> _logger;

    public OrderCreatedConsumer(ProductDbContext context, ILogger<OrderCreatedConsumer> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<OrderCreatedEvent> context)
    {
        var message = context.Message;
        _logger.LogInformation("Received OrderCreatedEvent for ProductId: {ProductId}, Quantity: {Quantity}", 
            message.ProductId, message.Quantity);

        var product = await _context.Products.FindAsync(message.ProductId);
        if (product != null && product.Stock >= message.Quantity)
        {
            var oldStock = product.Stock;
            product.Stock -= message.Quantity;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Product {ProductId} stock updated from {OldStock} to {NewStock}", 
                product.Id, oldStock, product.Stock);
        }
        else
        {
            _logger.LogWarning("Product {ProductId} not found or insufficient stock", message.ProductId);
        }
    }
}

