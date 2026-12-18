namespace SoundscapeStudio.Web.Domain;

public enum ServiceErrorKind
{
    None,
    Validation,
    NotFound,
    Conflict
}

public sealed record ServiceResult<T>(
    T? Value,
    ServiceErrorKind ErrorKind,
    string? ErrorMessage,
    IReadOnlyDictionary<string, string[]>? ValidationErrors = null)
{
    public bool IsSuccess => ErrorKind == ServiceErrorKind.None;
}

public static class ServiceResult
{
    public static ServiceResult<T> Success<T>(T value) =>
        new(value, ServiceErrorKind.None, null);

    public static ServiceResult<T> Validation<T>(
        string message,
        IReadOnlyDictionary<string, string[]>? errors = null) =>
        new(default, ServiceErrorKind.Validation, message, errors);

    public static ServiceResult<T> NotFound<T>(string message) =>
        new(default, ServiceErrorKind.NotFound, message);

    public static ServiceResult<T> Conflict<T>(string message) =>
        new(default, ServiceErrorKind.Conflict, message);
}
