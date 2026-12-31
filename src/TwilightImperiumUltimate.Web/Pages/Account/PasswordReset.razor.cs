using TwilightImperiumUltimate.Web.Models.Account;

namespace TwilightImperiumUltimate.Web.Pages.Account;

public partial class PasswordReset
{
    private AccountSubmission _submission = new();
    private bool _finished;

    [Parameter]
    [SupplyParameterFromQuery(Name = "code")]
    public string? Code { get; set; }

    [Inject]
    private ITwilightImperiumApiHttpClient HttpClient { get; set; } = default!;

    private ResetPasswordModel ResetPasswordModel { get; set; } = new();

    protected override void OnParametersSet()
    {
        if (ResetPasswordModel.ResetCode == Code)
            return;

        _submission = new();
        _finished = false;
        ResetPasswordModel = new() { ResetCode = Code };
    }

    private Task ResetPassword() => _finished ? Task.CompletedTask : _submission.RunAsync(SubmitAsync);

    private async Task<string> SubmitAsync()
    {
        var model = ResetPasswordModel;
        var request = new ResetPasswordRequest
        {
            Email = model.Email,
            NewPassword = model.NewPassword,
            ResetCode = model.ResetCode,
        };

        var result = await HttpClient.PostAsync<ResetPasswordRequest, PasswordResetResponse>(Paths.ApiPath_ResetPassword, request);
        if (result.StatusCode == HttpStatusCode.OK && model == ResetPasswordModel)
        {
            _finished = true;
            model.NewPassword = string.Empty;
            model.ConfirmNewPassword = string.Empty;
            return Strings.ResourceManager.GetString("PasswordReset_Success", Strings.Culture)!;
        }

        return result.StatusCode switch
        {
            HttpStatusCode.TooManyRequests => AccountSubmission.RateLimited,
            HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.NotFound or HttpStatusCode.Gone => Strings.PasswordReset_CredentialsInvalid,
            _ => AccountSubmission.Unavailable,
        };
    }
}
