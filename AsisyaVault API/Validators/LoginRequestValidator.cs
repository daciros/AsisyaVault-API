using AsisyaVault_API.DTOs;
using FluentValidation;

namespace AsisyaVault_API.Validators;

public class LoginRequestValidator : AbstractValidator<LoginRequestDto>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Username).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(4);
        RuleFor(x => x.TerminalId).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Criterio)
            .NotEmpty()
            .Must(c => string.Equals(c, "login", StringComparison.OrdinalIgnoreCase))
            .WithMessage("El criterio debe ser 'login'.");
    }
}
