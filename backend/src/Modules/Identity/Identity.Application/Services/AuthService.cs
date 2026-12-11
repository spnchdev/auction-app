using BuildingBlocks.Domain;
using FluentValidation;
using Identity.Application.Abstractions;
using Identity.Contracts;
using Identity.Domain;

namespace Identity.Application.Services;

/// <summary>
/// Handles user registration and JWT authentication.
/// </summary>
public sealed class AuthService
{
    private readonly IIdentityRepository _repository;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IJwtTokenGenerator _jwtGenerator;
    private readonly IValidator<RegisterRequest> _registerValidator;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly TimeProvider _timeProvider;

    public AuthService(
        IIdentityRepository repository,
        IPasswordHasherService passwordHasher,
        IJwtTokenGenerator jwtGenerator,
        IValidator<RegisterRequest> registerValidator,
        IValidator<LoginRequest> loginValidator,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _passwordHasher = passwordHasher;
        _jwtGenerator = jwtGenerator;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
        _timeProvider = timeProvider;
    }

    public async Task<RegisterResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        await _registerValidator.ValidateAndThrowAsync(request, ct);

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await _repository.EmailExistsAsync(normalizedEmail, ct))
        {
            throw new DomainException(
                "An account with this email already exists.",
                ErrorCodes.EmailAlreadyExists,
                statusCode: 409);
        }

        var user = User.Create(normalizedEmail, "pending", request.FullName, request.Phone, _timeProvider.GetUtcNow());
        var hash = _passwordHasher.HashPassword(user, request.Password);
        user.ChangePasswordHash(hash, _timeProvider.GetUtcNow());

        await _repository.AddUserAsync(user, ct);
        await _repository.SaveChangesAsync(ct);

        return new RegisterResponse(user.Id, user.Email, user.FullName);
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        await _loginValidator.ValidateAndThrowAsync(request, ct);

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _repository.GetUserByEmailAsync(normalizedEmail, ct);
        if (user is null || !_passwordHasher.VerifyPassword(user, request.Password))
        {
            throw new DomainException("Invalid email or password.", ErrorCodes.Unauthorized, statusCode: 401);
        }

        var (token, expiresAt) = _jwtGenerator.GenerateToken(user);
        return new LoginResponse(token, expiresAt, new UserSummaryDto(user.Id, user.Email, user.FullName));
    }
}
