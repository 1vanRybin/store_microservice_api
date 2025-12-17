namespace Shared.Events;

public record OrderCreatedEvent
{
    public int OrderId { get; init; }
    public int UserId { get; init; }
    public int ProductId { get; init; }
    public int Quantity { get; init; }
    public decimal TotalPrice { get; init; }
    public DateTime CreatedAt { get; init; }
}

