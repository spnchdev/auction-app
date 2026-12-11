namespace BuildingBlocks.Contracts;

/// <summary>
/// Standard paginated list envelope with server UTC timestamp for client timer sync.
/// </summary>
public sealed record PagedResult<T>
{
    public required IReadOnlyList<T> Items { get; init; }
    public required int Page { get; init; }
    public required int PageSize { get; init; }
    public required int TotalCount { get; init; }
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);
    public required DateTimeOffset ServerTimeUtc { get; init; }
}
