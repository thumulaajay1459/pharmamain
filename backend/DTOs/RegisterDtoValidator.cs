using FluentValidation;

public class RegisterDtoValidator : AbstractValidator<RegisterDto>
{
    public RegisterDtoValidator()
    {
        RuleFor(x => x.Username)
            .NotEmpty().WithMessage("Username is required.")
            .MinimumLength(6).WithMessage("Username must be at least 6 characters.")
            .Matches(@".*\d.*").WithMessage("Username must contain at least one numeric digit.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(6).WithMessage("Password must be at least 6 characters.")
            .Matches("[A-Z]").WithMessage("Password must contain one uppercase letter.")
            .Matches(@"\d").WithMessage("Password must contain one number.")
            .Matches("[^a-zA-Z0-9]").WithMessage("Password must contain one special character.");

        RuleFor(x => x.Role)
            .NotEmpty().WithMessage("Role is required.")
            .Must(r => r.ToLower() == "supplier" || r.ToLower() == "doctor")
            .WithMessage("Invalid role. Must be 'Supplier' or 'Doctor'");
    }
}
