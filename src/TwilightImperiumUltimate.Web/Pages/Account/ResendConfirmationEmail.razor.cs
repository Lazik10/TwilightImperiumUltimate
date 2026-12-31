using TwilightImperiumUltimate.Web.Models.Account;

namespace TwilightImperiumUltimate.Web.Pages.Account;

public partial class ResendConfirmationEmail
{
    private readonly AccountSubmission _submission = new();
    private bool _succeeded;

    [Inject]
    private ITwilightImperiumApiHttpClient HttpClient { get; set; } = default!;

    private ResendConfirmationEmailCodeModel ConfirmationEmailModel { get; } = new();

    private bool HasError => !_submission.IsBusy && !string.IsNullOrEmpty(_submission.Message);

    private Task ResendConfirmationEmailCode() => _succeeded ? Task.CompletedTask : _submission.RunAsync(SubmitAsync);

    private async Task<string> SubmitAsync()
    {
        var request = new ResendConfirmEmailRequest { Email = ConfirmationEmailModel.Email.Trim() };
        var result = await HttpClient.PostAsync<ResendConfirmEmailRequest, ResendConfirmEmailResponse>(Paths.ApiPath_ResendConfirmationEmail, request);
        if (result.StatusCode == HttpStatusCode.OK && result.Response.Success)
        {
            _succeeded = true;
            return result.Response.AlreadyConfirmed
                ? Strings.ResourceManager.GetString("Login_EmailAlreadyConfirmed", Strings.Culture)!
                : Strings.Login_ConfirmationEmailSent;
        }

        return result.StatusCode switch
        {
            HttpStatusCode.TooManyRequests => AccountSubmission.RateLimited,
            HttpStatusCode.ServiceUnavailable => Strings.ResourceManager.GetString("Login_ConfirmationDeliveryFailed", Strings.Culture)!,
            HttpStatusCode.BadRequest => Strings.Login_ConfirmationEmailSentFail,
            _ => AccountSubmission.Unavailable,
        };
    }
}
