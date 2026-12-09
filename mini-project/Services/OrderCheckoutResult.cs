namespace mini_project.Services;

/// <summary>Outcome of placing an order from the current cart.</summary>
public sealed class OrderCheckoutResult
{
    /// <summary>Set only when the order was committed.</summary>
    public int? OrderId { get; init; }

    public decimal TotalAmount { get; init; }

    public IReadOnlyList<OrderCheckoutError> Errors { get; init; } = [];

    public bool Succeeded => OrderId is not null && Errors.Count == 0;
}
