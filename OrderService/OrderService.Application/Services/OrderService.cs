using MassTransit;
using OrderService.Application.DTOs;
using OrderService.Application.Interfaces;
using OrderService.Domain.Entities;
using OrderService.Domain.Interfaces;
using Shared.Events;

namespace OrderService.Application.Services;

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IPublishEndpoint _publishEndpoint;

    public OrderService(IOrderRepository orderRepository, IPublishEndpoint publishEndpoint)
    {
        _orderRepository = orderRepository;
        _publishEndpoint = publishEndpoint;
    }

    public async Task<OrderDto?> GetOrderByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetByIdAsync(id, cancellationToken);
        return order != null ? MapToDto(order) : null;
    }

    public async Task<IEnumerable<OrderDto>> GetOrdersByUserIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        var orders = await _orderRepository.GetByUserIdAsync(userId, cancellationToken);
        return orders.Select(MapToDto);
    }

    public async Task<IEnumerable<OrderDto>> GetAllOrdersAsync(CancellationToken cancellationToken = default)
    {
        var orders = await _orderRepository.GetAllAsync(cancellationToken);
        return orders.Select(MapToDto);
    }

    public async Task<OrderDto> CreateOrderAsync(OrderDto orderDto, CancellationToken cancellationToken = default)
    {
        var order = new Domain.Entities.Order
        {
            UserId = orderDto.UserId,
            ProductId = orderDto.ProductId,
            Quantity = orderDto.Quantity,
            TotalPrice = orderDto.TotalPrice,
            CreatedAt = DateTime.UtcNow
        };

        var createdOrder = await _orderRepository.CreateAsync(order, cancellationToken);
        
        await _publishEndpoint.Publish(new OrderCreatedEvent
        {
            OrderId = createdOrder.Id,
            UserId = createdOrder.UserId,
            ProductId = createdOrder.ProductId,
            Quantity = createdOrder.Quantity,
            TotalPrice = createdOrder.TotalPrice,
            CreatedAt = createdOrder.CreatedAt
        }, cancellationToken);
        
        return MapToDto(createdOrder);
    }

    public async Task UpdateOrderAsync(OrderDto orderDto, CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetByIdAsync(orderDto.Id, cancellationToken);
        if (order == null)
            throw new KeyNotFoundException($"Order with id {orderDto.Id} not found");

        order.UserId = orderDto.UserId;
        order.ProductId = orderDto.ProductId;
        order.Quantity = orderDto.Quantity;
        order.TotalPrice = orderDto.TotalPrice;
        await _orderRepository.UpdateAsync(order, cancellationToken);
    }

    public async Task DeleteOrderAsync(int id, CancellationToken cancellationToken = default)
    {
        await _orderRepository.DeleteAsync(id, cancellationToken);
    }

    private static OrderDto MapToDto(Domain.Entities.Order order)
    {
        return new OrderDto
        {
            Id = order.Id,
            UserId = order.UserId,
            ProductId = order.ProductId,
            Quantity = order.Quantity,
            TotalPrice = order.TotalPrice,
            CreatedAt = order.CreatedAt
        };
    }
}

