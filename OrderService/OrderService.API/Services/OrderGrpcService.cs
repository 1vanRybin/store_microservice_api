using Grpc.Core;
using OrderService.Application.DTOs;
using OrderService.Application.Interfaces;
using OrderService.Protos;

namespace OrderService.API.Services;

public class OrderGrpcService : OrderService.Protos.OrderService.OrderServiceBase
{
    private readonly IOrderService _orderService;

    public OrderGrpcService(IOrderService orderService)
    {
        _orderService = orderService;
    }

    public override async Task<GetUserOrdersResponse> GetUserOrders(GetUserOrdersRequest request, ServerCallContext context)
    {
        var orders = await _orderService.GetOrdersByUserIdAsync(request.UserId, context.CancellationToken);
        var response = new GetUserOrdersResponse();
        response.Orders.AddRange(orders.Select(o => new OrderResponse
        {
            Id = o.Id,
            UserId = o.UserId,
            ProductId = o.ProductId,
            Quantity = o.Quantity,
            TotalPrice = (double)o.TotalPrice,
            CreatedAt = o.CreatedAt.ToString("O")
        }));

        return response;
    }

    public override async Task<OrderResponse> GetOrder(GetOrderRequest request, ServerCallContext context)
    {
        var order = await _orderService.GetOrderByIdAsync(request.Id, context.CancellationToken);
        if (order != null)
        {
            return new OrderResponse
            {
                Id = order.Id,
                UserId = order.UserId,
                ProductId = order.ProductId,
                Quantity = order.Quantity,
                TotalPrice = (double)order.TotalPrice,
                CreatedAt = order.CreatedAt.ToString("O")
            };
        }

        throw new RpcException(new Status(StatusCode.NotFound, $"Order with id {request.Id} not found"));
    }
}

