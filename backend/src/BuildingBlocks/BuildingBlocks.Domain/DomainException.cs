namespace BuildingBlocks.Domain;

/// <summary>
/// Domain rule violation mapped to an RFC 7807 ProblemDetails HTTP response.
/// </summary>
public class DomainException : Exception
{
    public int StatusCode { get; }
    public string Code { get; }
    public IReadOnlyDictionary<string, object?>? Extensions { get; }

    public DomainException(
        string message,
        string code,
        int statusCode = 400,
        IReadOnlyDictionary<string, object?>? extensions = null)
        : base(message)
    {
        Code = code;
        StatusCode = statusCode;
        Extensions = extensions;
    }
}
