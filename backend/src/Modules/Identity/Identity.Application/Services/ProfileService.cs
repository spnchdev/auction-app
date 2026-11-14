using BuildingBlocks.Contracts;
using BuildingBlocks.Domain;
using FluentValidation;
using Identity.Application.Abstractions;
using Identity.Contracts;

namespace Identity.Application.Services;

/// <summary>
/// Manages user profile updates, password changes, and virtual wallet operations.
/// </summary>
public sealed class ProfileService
{
    private readonly IIdentityRepository _repository;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IValidator<UpdateProfileRequest> _updateValidator;
    private readonly IValidator<ChangePasswordRequest> _passwordValidator;
    private readonly IValidator<DepositRequest> _depositValidator;
    private readonly TimeProvider _timeProvider;

    public ProfileService(
        IIdentityRepository repository,
        IPasswordHasherService passwordHasher,
        IValidator<UpdateProfileRequest> updateValidator,
        IValidator<ChangePasswordRequest> passwordValidator,
        IValidator<DepositRequest> depositValidator,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _passwordHasher = passwordHasher;
        _updateValidator = updateValidator;
        _passwordValidator = passwordValidator;
        _depositValidator = depositValidator;
        _timeProvider = timeProvider;
    }

    public async Task<ProfileDto> GetProfileAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _repository.GetUserByIdAsync(userId, ct)
            ?? throw new DomainException("User not found.", ErrorCodes.NotFound, statusCode: 404);

        return new ProfileDto(user.Id, user.Email, user.FullName, user.Phone, user.Balance, user.HeldBalance);
    }

    public async Task<ProfileDto> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken ct = default)
    {
        await _updateValidator.ValidateAndThrowAsync(request, ct);

        var user = await _repository.GetUserByIdAsync(userId, ct)
            ?? throw new DomainException("User not found.", ErrorCodes.NotFound, statusCode: 404);

        user.UpdateProfile(request.FullName, request.Phone, _timeProvider.GetUtcNow());
        await _repository.SaveChangesAsync(ct);

        return new ProfileDto(user.Id, user.Email, user.FullName, user.Phone, user.Balance, user.HeldBalance);
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct = default)
    {
        await _passwordValidator.ValidateAndThrowAsync(request, ct);

        var user = await _repository.GetUserByIdAsync(userId, ct)
            ?? throw new DomainException("User not found.", ErrorCodes.NotFound, statusCode: 404);

        if (!_passwordHasher.VerifyPassword(user, request.CurrentPassword))
        {
            throw new DomainException("Current password is incorrect.", ErrorCodes.ValidationError, statusCode: 400);
        }

        var newHash = _passwordHasher.HashPassword(user, request.NewPassword);
        user.ChangePasswordHash(newHash, _timeProvider.GetUtcNow());
        await _repository.SaveChangesAsync(ct);
    }

    public async Task<WalletBalanceDto> DepositAsync(Guid userId, DepositRequest request, CancellationToken ct = default)
    {
        await _depositValidator.ValidateAndThrowAsync(request, ct);

        var user = await _repository.GetUserByIdAsync(userId, ct)
            ?? throw new DomainException("User not found.", ErrorCodes.NotFound, statusCode: 404);

        var tx = user.Deposit(request.Amount, _timeProvider.GetUtcNow());
        await _repository.AddWalletTransactionAsync(tx, ct);
        await _repository.SaveChangesAsync(ct);

        return new WalletBalanceDto(user.Balance, user.HeldBalance);
    }

    public async Task<PagedResult<WalletTransactionDto>> GetWalletTransactionsAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var clampedPage = Math.Max(1, page);
        var clampedSize = Math.Clamp(pageSize, 1, 100);
        var result = await _repository.GetWalletTransactionsAsync(
            userId, clampedPage, clampedSize, _timeProvider.GetUtcNow(), ct);

        return new PagedResult<WalletTransactionDto>
        {
            Items = result.Items.Select(t => new WalletTransactionDto(
                t.Id, t.LotId, t.Type.ToString(), t.Amount, t.Description, t.CreatedAt)).ToList(),
            Page = result.Page,
            PageSize = result.PageSize,
            TotalCount = result.TotalCount,
            ServerTimeUtc = result.ServerTimeUtc
        };
    }
}
