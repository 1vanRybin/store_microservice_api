using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderService.Application.DTOs;
using OrderService.Application.Interfaces;

namespace OrderService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(IOrderService orderService, ILogger<OrdersController> logger)
    {
        _orderService = orderService;
        _logger = logger;
    }

    [HttpGet("user/{userId}")]
    public async Task<ActionResult<IEnumerable<OrderDto>>> GetUserOrders(int userId, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Getting orders for user {UserId}", userId);
        var orders = await _orderService.GetOrdersByUserIdAsync(userId, cancellationToken);
        return Ok(orders);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<OrderDto>> GetOrder(int id, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Getting order {OrderId}", id);
        var order = await _orderService.GetOrderByIdAsync(id, cancellationToken);
        if (order == null)
        {
            return NotFound();
        }
        return Ok(order);
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<OrderDto>>> GetAllOrders(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Getting all orders");
        var orders = await _orderService.GetAllOrdersAsync(cancellationToken);
        return Ok(orders);
    }

    [HttpPost]
    public async Task<ActionResult<OrderDto>> CreateOrder([FromBody] OrderDto orderDto, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Creating order for user {UserId}", orderDto.UserId);
        var createdOrder = await _orderService.CreateOrderAsync(orderDto, cancellationToken);
        return CreatedAtAction(nameof(GetOrder), new { id = createdOrder.Id }, createdOrder);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateOrder(int id, [FromBody] OrderDto orderDto, CancellationToken cancellationToken)
    {
        if (id != orderDto.Id)
        {
            return BadRequest();
        }

        _logger.LogInformation("Updating order {OrderId}", id);
        await _orderService.UpdateOrderAsync(orderDto, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteOrder(int id, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Deleting order {OrderId}", id);
        await _orderService.DeleteOrderAsync(id, cancellationToken);
        return NoContent();
    }
}

