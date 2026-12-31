using FluentValidation;
using TwilightImperiumUltimate.Web.Models.Account;
using TwilightImperiumUltimate.Web.Resources;

namespace TwilightImperiumUltimate.Web.Validators.Account;

public class RegisterModelValidator : AbstractValidator<RegistrationModel>
{
    public RegisterModelValidator()
    {
        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessages.Register_EmptyEmail)
            .MaximumLength(256).WithMessage(Message("Register_EmailLength"))
            .EmailAddress().WithMessage(ValidationMessages.Register_EmailNotValid);

        RuleFor(x => x.UserName)
            .NotEmpty().WithMessage(Message("Register_EmptyUserName"))
            .MaximumLength(256).WithMessage(Message("Register_UserNameLength"))
            .Must(name => string.IsNullOrEmpty(name) || name.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-' or '+'))
            .WithMessage(Message("Register_UserNameRequirements"));

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage(ValidationMessages.Register_EmptyPassword)
            .MinimumLength(6).WithMessage(ValidationMessages.Register_PasswordSixCharacters)
            .Matches(@"[A-Z]").WithMessage(ValidationMessages.Register_PasswordOneUpperLetter)
            .Matches(@"[a-z]").WithMessage(ValidationMessages.Register_PasswordOneLowerLetter)
            .Matches(@"[0-9]").WithMessage(ValidationMessages.Register_PasswordOneDigit)
            .Matches(@"[\W_]").WithMessage(ValidationMessages.Register_PasswordOneNonAlphaNumeric);

        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.Password).WithMessage(ValidationMessages.Register_ConfirmPasswordMatch);
    }

    private static string Message(string key) => ValidationMessages.ResourceManager.GetString(key, ValidationMessages.Culture)!;
}
