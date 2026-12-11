using FluentValidation;
using Identity.Contracts;

namespace Identity.Application.Validators;

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    private const string EmailTldPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
    private const string PhonePattern = @"^\+?[0-9\s\-()]{7,30}$";

    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .Matches(EmailTldPattern).WithMessage("Email must be a valid email address with a domain.")
            .MaximumLength(255);

        RuleFor(x => x.FullName)
            .NotEmpty()
            .Must(v => v.Trim().Length is >= 2 and <= 150)
            .WithMessage("FullName must be between 2 and 150 characters.");

        RuleFor(x => x.Phone)
            .MaximumLength(30)
            .Matches(PhonePattern).WithMessage("Phone must contain 7 to 30 valid phone characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Phone));

        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(128)
            .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain at least one digit.");
    }
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(255);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(128);
    }
}

public sealed class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    private const string PhonePattern = @"^\+?[0-9\s\-()]{7,30}$";

    public UpdateProfileRequestValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty()
            .Must(v => v.Trim().Length is >= 2 and <= 150)
            .WithMessage("FullName must be between 2 and 150 characters.");

        RuleFor(x => x.Phone)
            .MaximumLength(30)
            .Matches(PhonePattern).WithMessage("Phone must contain 7 to 30 valid phone characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Phone));
    }
}

public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().MaximumLength(128);
        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(128)
            .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain at least one digit.")
            .NotEqual(x => x.CurrentPassword).WithMessage("New password must differ from current password.");
    }
}

public sealed class DepositRequestValidator : AbstractValidator<DepositRequest>
{
    public DepositRequestValidator()
    {
        RuleFor(x => x.Amount)
            .GreaterThan(0m)
            .LessThanOrEqualTo(1_000_000m)
            .PrecisionScale(18, 2, ignoreTrailingZeros: true)
            .WithMessage("Amount must be between 0.01 and 1,000,000 with at most 2 decimal places.");
    }
}
