using FluentValidation;
using TwilightImperiumUltimate.Web.Models.Account;

namespace TwilightImperiumUltimate.Web.Validators.Account;

public class ResendConfirmationEmailCodeModelValidator : AbstractValidator<ResendConfirmationEmailCodeModel>
{
    public ResendConfirmationEmailCodeModelValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage(ValidationMessages.Register_EmptyEmail)
            .EmailAddress().WithMessage(ValidationMessages.Register_EmailNotValid);
    }
}
