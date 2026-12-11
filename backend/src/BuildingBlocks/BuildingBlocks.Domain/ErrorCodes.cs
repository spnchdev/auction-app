namespace BuildingBlocks.Domain;

/// <summary>
/// Canonical domain and API error codes defined in docs/05-api-and-realtime-contracts.md.
/// </summary>
public static class ErrorCodes
{
    public const string ValidationError = "VALIDATION_ERROR";
    public const string BidTooLow = "BID_TOO_LOW";
    public const string CannotBidOwnLot = "CANNOT_BID_OWN_LOT";
    public const string AlreadyHighestBidder = "ALREADY_HIGHEST_BIDDER";
    public const string AuctionNotActive = "AUCTION_NOT_ACTIVE";
    public const string InsufficientBalance = "INSUFFICIENT_BALANCE";
    public const string InvalidFile = "INVALID_FILE";
    public const string Unauthorized = "UNAUTHORIZED";
    public const string Forbidden = "FORBIDDEN";
    public const string NotFound = "NOT_FOUND";
    public const string ConcurrencyConflict = "CONCURRENCY_CONFLICT";
    public const string EmailAlreadyExists = "EMAIL_ALREADY_EXISTS";
}
