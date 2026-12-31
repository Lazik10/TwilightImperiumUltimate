using Microsoft.AspNetCore.Components.Authorization;
using TwilightImperiumUltimate.Web.Models.Account;
using TwilightImperiumUltimate.Web.Services.Authentication;

namespace TwilightImperiumUltimate.Web.Pages.Account;

public sealed partial class Login : IDisposable
{
    private readonly AccountSubmission _submission = new();
    private readonly CancellationTokenSource _lifetime = new();

    [Inject]
    private NavigationManager NavigationManager { get; set; } = default!;

    [Inject]
    private ILoginService LoginService { get; set; } = default!;

    [Inject]
    private AuthenticationStateProvider AuthenticationStateProvider { get; set; } = default!;

    private LoginModel LoginModel { get; } = new();

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
        GC.SuppressFinalize(this);
    }

    private Task LoginUser() => _submission.RunAsync(SubmitAsync);

    private void ResendConfirmation() => NavigationManager.NavigateTo(Pages.ResendConfirmationEmail);

    private void RestorePassword() => NavigationManager.NavigateTo(Pages.ResendPasswordRecoveryEmail);

    private async Task<string> SubmitAsync()
    {
        var token = _lifetime.Token;
        var (success, status) = await LoginService.LoginAsync(LoginModel, token);
        token.ThrowIfCancellationRequested();
        if (!success)
        {
            return status switch
            {
                HttpStatusCode.TooManyRequests => AccountSubmission.RateLimited,
                >= HttpStatusCode.BadRequest and < HttpStatusCode.InternalServerError and not HttpStatusCode.RequestTimeout => Strings.Login_FailedUnauthorized,
                _ => AccountSubmission.Unavailable,
            };
        }

        if (AuthenticationStateProvider is TwilightImperiumAuthenticationStateProvider provider)
            await provider.NotifyUserLogin();

        token.ThrowIfCancellationRequested();
        NavigationManager.NavigateTo(Pages.Index);
        return string.Empty;
    }
}
