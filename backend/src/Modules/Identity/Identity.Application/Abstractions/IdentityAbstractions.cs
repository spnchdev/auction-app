using BuildingBlocks.Contracts;
using Identity.Domain;

namespace Identity.Application.Abstractions;

public interface IIdentityRepository
{
    Task<User?> GetUserByIdAsync(Guid userId, CancellationToken ct = default);
    Task<User?> GetUserByEmailAsync(string email, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
    Task AddUserAsync(User user, CancellationToken ct = default);
    Task AddWalletTransactionAsync(WalletTransaction transaction, CancellationToken ct = default);
    Task<PagedResult<WalletTransaction>> GetWalletTransactionsAsync(
        Guid userId,
        int page,
        int pageSize,
        DateTimeOffset now,
        CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IPasswordHasherService
{
    string HashPassword(User user, string password);
    bool VerifyPassword(User user, string password);
}

public interface IJwtTokenGenerator
{
    (string Token, DateTimeOffset ExpiresAt) GenerateToken(User user);
}
