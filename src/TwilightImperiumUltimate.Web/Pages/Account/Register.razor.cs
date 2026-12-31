using TwilightImperiumUltimate.Contracts.ApiContracts.Account;
using TwilightImperiumUltimate.Web.Models.Account;

namespace TwilightImperiumUltimate.Web.Pages.Account;

public sealed partial class Register
{
    private readonly AccountSubmission _submission = new();
    private bool _finished;
    private bool _succeeded;

    [Inject]
    private ITwilightImperiumApiHttpClient HttpClient { get; set; } = default!;

    private RegistrationModel RegistrationUserModel { get; set; } = new();

    private string StatusMessage => _submission.IsBusy ? string.Empty : _submission.Message;

    private Task RegisterUser() => _finished ? Task.CompletedTask : _submission.RunAsync(SubmitAsync, Strings.Register_FailedUnknown);

    private void ShowValidationErrors() => _submission.Clear();

    private async Task<string> SubmitAsync()
    {
        var request = new RegistrationRequest
        {
            UserName = RegistrationUserModel.UserName,
            Email = RegistrationUserModel.Email,
            Password = RegistrationUserModel.Password,
        };

        var result = await HttpClient.PostAsync<RegistrationRequest, RegistrationResponse>(Paths.ApiPath_AccountRegister, request);
        if (result.StatusCode is HttpStatusCode.OK or HttpStatusCode.Accepted)
        {
            _finished = true;
            _succeeded = result.StatusCode == HttpStatusCode.OK;
            RegistrationUserModel = new();
        }

        return result.StatusCode switch
        {
            HttpStatusCode.OK => Strings.ResourceManager.GetString("Register_CheckInbox", Strings.Culture)!,
            HttpStatusCode.Accepted => Strings.ResourceManager.GetString("Register_MailUnavailable", Strings.Culture)!,
            HttpStatusCode.Conflict => Strings.Registration_UsernameExists,
            HttpStatusCode.BadRequest => Strings.Register_FailedBadRequest,
            HttpStatusCode.TooManyRequests => AccountSubmission.RateLimited,
            _ => Strings.Register_FailedUnknown,
        };
    }
}
