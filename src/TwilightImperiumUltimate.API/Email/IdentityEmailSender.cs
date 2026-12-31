using Microsoft.AspNetCore.Identity;
using TwilightImperiumUltimate.Core.Entities.Users;

namespace TwilightImperiumUltimate.API.Email;

public class IdentityEmailSender(SmtpMailer smtpMailer) : IEmailSender<TwilightImperiumUser>
{
    public async Task SendConfirmationLinkAsync(TwilightImperiumUser user, string email, string confirmationLink)
    {
        await SendPrivatelyAsync(() => smtpMailer.SendConfirmationLinkAsync(user, email, confirmationLink));
    }

    public async Task SendPasswordResetCodeAsync(TwilightImperiumUser user, string email, string resetCode)
    {
        await SendPrivatelyAsync(() => smtpMailer.SendPasswordResetCodeAsync(user, email, resetCode));
    }

    public async Task SendPasswordResetLinkAsync(TwilightImperiumUser user, string email, string resetLink)
    {
        await SendPrivatelyAsync(() => smtpMailer.SendPasswordResetLinkAsync(user, email, resetLink));
    }

    private static async Task SendPrivatelyAsync(Func<Task> send)
    {
        try
        {
            await send();
        }
        catch (AccountEmailException)
        {
            // Already logged by SmtpMailer. Identity must not disclose whether the account exists.
        }
    }
}
