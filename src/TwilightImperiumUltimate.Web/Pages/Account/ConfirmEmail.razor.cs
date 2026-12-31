using TwilightImperiumUltimate.Web.Services.User;

namespace TwilightImperiumUltimate.Web.Pages.Account;

public partial class ConfirmEmail
{
    private AccountSubmission _submission = new();
    private (string? Id, string? Code)? _link;
    private bool _confirmed;

    [Parameter]
    [SupplyParameterFromQuery(Name = "userId")]
    public string? Id { get; set; }

    [Parameter]
    [SupplyParameterFromQuery(Name = "code")]
    public string? Code { get; set; }

    [Inject]
    private IUserService UserService { get; set; } = default!;

    protected override Task OnParametersSetAsync()
    {
        if (_link == (Id, Code))
            return Task.CompletedTask;

        _link = (Id, Code);
        _confirmed = false;
        _submission = new();
        return _submission.RunAsync(ConfirmAsync);
    }

    private async Task<string> ConfirmAsync()
    {
        var submission = _submission;
        if (string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(Code) || !await UserService.ConfirmEmailAsync(Id, Code))
            return Strings.ConfirmEmail_UserEmailValidationFailed;

        if (submission == _submission)
            _confirmed = true;

        return Strings.ConfirmEmail_UserEmailValidationSuccess;
    }
}
