namespace EmsiFind.Services;

/// <summary>Why a service operation failed, so the controller can pick the HTTP answer.</summary>
public enum ServiceError
{
    None,
    /// <summary>The entity does not exist -> 404.</summary>
    NotFound,
    /// <summary>The current user does not own the entity -> 403.</summary>
    Forbidden,
    /// <summary>A business rule was violated -> French message shown to the user.</summary>
    Rule
}

/// <summary>
/// Outcome of a service operation. Rule violations are returned, not thrown.
/// </summary>
public class ServiceResult
{
    public bool Succeeded => Error == ServiceError.None;
    public ServiceError Error { get; protected init; }
    /// <summary>French message for the user (set when Error is Rule).</summary>
    public string? Message { get; protected init; }

    public static ServiceResult Ok() => new();
    public static ServiceResult Fail(string message) => new() { Error = ServiceError.Rule, Message = message };
    public static ServiceResult NotFound() =>
        new() { Error = ServiceError.NotFound, Message = "Élément introuvable." };
    public static ServiceResult Forbidden() =>
        new() { Error = ServiceError.Forbidden, Message = "Action non autorisée." };
}

/// <summary>Outcome of a service operation that returns a value on success.</summary>
public class ServiceResult<T> : ServiceResult
{
    public T? Value { get; private init; }

    public static ServiceResult<T> Ok(T value) => new() { Value = value };
    public static new ServiceResult<T> Fail(string message) => new() { Error = ServiceError.Rule, Message = message };
    public static new ServiceResult<T> NotFound() =>
        new() { Error = ServiceError.NotFound, Message = "Élément introuvable." };
    public static new ServiceResult<T> Forbidden() =>
        new() { Error = ServiceError.Forbidden, Message = "Action non autorisée." };
}
