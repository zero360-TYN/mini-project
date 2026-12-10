namespace mini_project.Services;

/// <summary>Result of an admin assigning a driver to one order.</summary>
public sealed class DeliveryAssignmentResult
{
    public bool Succeeded { get; private init; }

    public string Message { get; private init; } = string.Empty;

    public static DeliveryAssignmentResult Success(string message) =>
        new() { Succeeded = true, Message = message };

    public static DeliveryAssignmentResult Failure(string message) =>
        new() { Succeeded = false, Message = message };
}
