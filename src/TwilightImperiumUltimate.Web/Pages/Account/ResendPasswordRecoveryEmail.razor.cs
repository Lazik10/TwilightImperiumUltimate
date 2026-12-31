using TwilightImperiumUltimate.Web.Models.Account;

namespace TwilightImperiumUltimate.Web.Pages.Account;

public partial class ResendPasswordRecoveryEmail
{
    private readonly AccountSubmission _submission = new();
    private bool _succeeded;

    [Inject]
    private ITwilightImperiumApiHttpClient HttpClient { get; set; } = default!;

    private ResendPasswordRecoveryEmailModel PasswordRecoveryModel { get; } = new();

    private Task ResendPasswordRecoveryEmailCode() => _succeeded ? Task.CompletedTask : _submission.RunAsync(SubmitAsync);

    private async Task<string> SubmitAsync()
    {
        var request = new ResendPasswordRecoveryEmailRequest { Email = PasswordRecoveryModel.Email };
        var result = await HttpClient.PostAsync<ResendPasswordRecoveryEmailRequest, ResendPasswordRecoveryEmailResponse>(Paths.ApiPath_ForgotPassword, request);
        if (result.StatusCode == HttpStatusCode.OK && result.Response.Success)
        {
            _succeeded = true;
            return Strings.Login_PasswordRecoveryEmailSend;
        }

        return result.StatusCode switch
        {
            HttpStatusCode.TooManyRequests => AccountSubmission.RateLimited,
            HttpStatusCode.NotFound => Strings.ResourceManager.GetString("Login_PasswordRecoveryAccountNotFound", Strings.Culture)!,
            HttpStatusCode.Conflict => Strings.ResourceManager.GetString("Login_PasswordRecoveryNotConfirmed", Strings.Culture)!,
            HttpStatusCode.ServiceUnavailable => Strings.ResourceManager.GetString("Login_PasswordRecoveryDeliveryFailed", Strings.Culture)!,
            HttpStatusCode.BadRequest => Strings.Login_PasswordRecoveryEmailSendFailed,
            _ => AccountSubmission.Unavailable,
        };
    }
}
