using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BuildingBlocks.Domain;
using BuildingBlocks.Infrastructure.Options;
using Identity.Application.Abstractions;
using Identity.Contracts;
using Identity.Domain;
using Identity.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Identity.Infrastructure.Security;

internal sealed class PasswordHasherService : IPasswordHasherService
{
    private readonly PasswordHasher<User> _hasher = new();

    public string HashPassword(User user, string password)
        => _hasher.HashPassword(user, password);

    public bool VerifyPassword(User user, string password)
        => _hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;
}

internal sealed class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly JwtOptions _options;
    private readonly TimeProvider _timeProvider;

    public JwtTokenGenerator(IOptions<JwtOptions> options, TimeProvider timeProvider)
    {
        _options = options.Value;
        _timeProvider = timeProvider;
    }

    public (string Token, DateTimeOffset ExpiresAt) GenerateToken(User user)
    {
        var now = _timeProvider.GetUtcNow();
        var expiresAt = now.AddMinutes(_options.ExpirationMinutes);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Name, user.FullName),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}

internal sealed class WalletHoldService : IWalletHoldService
{
    private const int MaxConcurrencyRetries = 3;
    private readonly IdentityDbContext _db;
    private readonly TimeProvider _timeProvider;

    public WalletHoldService(IdentityDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public Task HoldFundsAsync(Guid userId, decimal amount, Guid lotId, CancellationToken ct = default)
        => ExecuteWithRetryAsync(userId, user => user.HoldFunds(amount, lotId, _timeProvider.GetUtcNow()), ct);

    public Task ReleaseFundsAsync(Guid userId, decimal amount, Guid lotId, CancellationToken ct = default)
        => ExecuteWithRetryAsync(userId, user => user.ReleaseFunds(amount, lotId, _timeProvider.GetUtcNow()), ct);

    public Task DebitHeldFundsAsync(Guid userId, decimal amount, Guid lotId, CancellationToken ct = default)
        => ExecuteWithRetryAsync(userId, user => user.DebitHeldFunds(amount, lotId, _timeProvider.GetUtcNow()), ct);

    public Task CreditEscrowPayoutAsync(Guid sellerId, decimal amount, Guid lotId, CancellationToken ct = default)
        => ExecuteWithRetryAsync(sellerId, seller => seller.CreditPayout(amount, lotId, _timeProvider.GetUtcNow()), ct);

    public Task<string> GetMaskedUserNameAsync(Guid userId, CancellationToken ct = default)
    {
        var suffix = userId.ToString("N")[^3..];
        return Task.FromResult($"user_***{suffix}");
    }

    private async Task ExecuteWithRetryAsync(
        Guid userId,
        Func<User, WalletTransaction> operation,
        CancellationToken ct)
    {
        for (var attempt = 1; attempt <= MaxConcurrencyRetries; attempt++)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct)
                ?? throw new DomainException("User not found.", ErrorCodes.NotFound, 404);

            var tx = operation(user);
            await _db.WalletTransactions.AddAsync(tx, ct);

            try
            {
                await _db.SaveChangesAsync(ct);
                return;
            }
            catch (DbUpdateConcurrencyException) when (attempt < MaxConcurrencyRetries)
            {
                _db.ChangeTracker.Clear();
            }
        }
    }
}
