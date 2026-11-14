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
    private readonly IIdentityRepository _repository;
    private readonly TimeProvider _timeProvider;

    public WalletHoldService(IIdentityRepository repository, TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public async Task HoldFundsAsync(Guid userId, decimal amount, Guid lotId, CancellationToken ct = default)
    {
        var user = await _repository.GetUserByIdAsync(userId, ct)
            ?? throw new DomainException("User not found.", ErrorCodes.NotFound, 404);
        var tx = user.HoldFunds(amount, lotId, _timeProvider.GetUtcNow());
        await _repository.AddWalletTransactionAsync(tx, ct);
        await _repository.SaveChangesAsync(ct);
    }

    public async Task ReleaseFundsAsync(Guid userId, decimal amount, Guid lotId, CancellationToken ct = default)
    {
        var user = await _repository.GetUserByIdAsync(userId, ct)
            ?? throw new DomainException("User not found.", ErrorCodes.NotFound, 404);
        var tx = user.ReleaseFunds(amount, lotId, _timeProvider.GetUtcNow());
        await _repository.AddWalletTransactionAsync(tx, ct);
        await _repository.SaveChangesAsync(ct);
    }

    public async Task DebitHeldFundsAsync(Guid userId, decimal amount, Guid lotId, CancellationToken ct = default)
    {
        var user = await _repository.GetUserByIdAsync(userId, ct)
            ?? throw new DomainException("User not found.", ErrorCodes.NotFound, 404);
        var tx = user.DebitHeldFunds(amount, lotId, _timeProvider.GetUtcNow());
        await _repository.AddWalletTransactionAsync(tx, ct);
        await _repository.SaveChangesAsync(ct);
    }

    public async Task CreditEscrowPayoutAsync(Guid sellerId, decimal amount, Guid lotId, CancellationToken ct = default)
    {
        var seller = await _repository.GetUserByIdAsync(sellerId, ct)
            ?? throw new DomainException("Seller not found.", ErrorCodes.NotFound, 404);
        var tx = seller.CreditPayout(amount, lotId, _timeProvider.GetUtcNow());
        await _repository.AddWalletTransactionAsync(tx, ct);
        await _repository.SaveChangesAsync(ct);
    }

    public async Task<string> GetMaskedUserNameAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _repository.GetUserByIdAsync(userId, ct);
        if (user is null)
        {
            return "user_***";
        }

        var suffix = userId.ToString("N")[^3..];
        return $"user_***{suffix}";
    }
}
