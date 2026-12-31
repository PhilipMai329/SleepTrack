namespace Sleeptrack.Services
{
    public enum ServiceStatus
    {
        Ok,
        NotFound,
        Invalid
    }

    public sealed record ServiceError(string Field, string MessageKey);

    /// <summary>Résultat d'une opération de service.</summary>
    public sealed class ServiceResult<T>
    {
        public ServiceStatus Status { get; private init; }
        public T? Value { get; private init; }
        public IReadOnlyList<ServiceError> Errors { get; private init; } = [];

        public static ServiceResult<T> Ok(T value) => new() { Status = ServiceStatus.Ok, Value = value };

        public static ServiceResult<T> NotFound() => new() { Status = ServiceStatus.NotFound };

        public static ServiceResult<T> Invalid(IReadOnlyList<ServiceError> errors) =>
            new() { Status = ServiceStatus.Invalid, Errors = errors };

        public static ServiceResult<T> Invalid(string field, string messageKey) =>
            Invalid([new ServiceError(field, messageKey)]);
    }
}
