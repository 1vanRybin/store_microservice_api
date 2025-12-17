namespace ProductService.Domain.Events;

public record ProductStockUpdatedEvent
{
    public int ProductId { get; init; }
    public int NewStock { get; init; }
    public int OldStock { get; init; }
    public DateTime UpdatedAt { get; init; }
}

