namespace Identity.Contracts;

public sealed record RegisterRequest(
    string Email,
    string Password,
    string FullName,
    string? Phone = null);

public sealed record RegisterResponse(
    Guid UserId,
    string Email,
    string FullName);

public sealed record LoginRequest(
    string Email,
    string Password);

public sealed record UserSummaryDto(
    Guid Id,
    string Email,
    string FullName);

public sealed record LoginResponse(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    UserSummaryDto User);

public sealed record ProfileDto(
    Guid Id,
    string Email,
    string FullName,
    string? Phone,
    decimal Balance,
    decimal HeldBalance);

public sealed record UpdateProfileRequest(
    string FullName,
    string? Phone);

public sealed record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword);

public sealed record DepositRequest(decimal Amount);

public sealed record WalletBalanceDto(
    decimal Balance,
    decimal HeldBalance);

public sealed record WalletTransactionDto(
    Guid Id,
    Guid? LotId,
    string Type,
    decimal Amount,
    string Description,
    DateTimeOffset CreatedAt);
