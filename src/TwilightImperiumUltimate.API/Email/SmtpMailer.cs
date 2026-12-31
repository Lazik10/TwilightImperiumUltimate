using System.Net.Sockets;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using TwilightImperiumUltimate.API.Options;
using TwilightImperiumUltimate.Business.Email;
using TwilightImperiumUltimate.Core.Entities.Users;

namespace TwilightImperiumUltimate.API.Email;

public class SmtpMailer(
    IOptions<SmtpOptions> smtpOptions,
    IOptions<FrontendOptions> frontendOptions,
    ILogger<SmtpMailer> logger) : IDisposable
{
    private const int TimeoutMilliseconds = 30000;

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Sends registration confirmation directly to the user's email address.</summary>
    /// <param name="user">The persisted Identity user.</param>
    /// <param name="code">The Base64Url-encoded confirmation token, without URL or HTML escaping.</param>
    /// <returns>A task completing after SMTP acceptance.</returns>
    /// <exception cref="AccountEmailException">Configuration or delivery failed.</exception>
    public Task SendRegistrationConfirmationAsync(TwilightImperiumUser user, string code)
    {
        ArgumentNullException.ThrowIfNull(user);
        return SendEmailAsync(user.Email, "Confirmation Email", links => links.Confirmation(user.Id, code));
    }

    public Task SendConfirmationLinkAsync(TwilightImperiumUser user, string email, string confirmationLink)
    {
        ArgumentNullException.ThrowIfNull(user);
        return SendEmailAsync(email, "Confirmation Email", links => links.ConfirmationFromLink(confirmationLink));
    }

    public Task SendPasswordResetCodeAsync(TwilightImperiumUser user, string email, string resetCode)
    {
        ArgumentNullException.ThrowIfNull(user);
        return SendEmailAsync(email, "Password Reset Code", links => links.PasswordReset(resetCode));
    }

    public Task SendPasswordResetLinkAsync(TwilightImperiumUser user, string email, string resetLink)
    {
        ArgumentNullException.ThrowIfNull(user);
        return SendEmailAsync(email, "Password Reset Link", links => links.PasswordResetFromLink(resetLink));
    }

    protected virtual void Dispose(bool disposing)
    {
    }

    private static bool IsDeliveryFailure(Exception error) => error is
        IOException or SocketException or TimeoutException or OperationCanceledException or
        MailKit.CommandException or MailKit.ProtocolException or AuthenticationException or
        System.Security.Authentication.AuthenticationException or NotSupportedException or
        InvalidOperationException or ArgumentException or FormatException or ParseException or OptionsValidationException;

    private async Task SendEmailAsync(string? to, string subject, Func<AccountEmailLinks, string> createBody)
    {
        try
        {
            var smtp = smtpOptions.Value;
            ArgumentException.ThrowIfNullOrWhiteSpace(smtp.Host);
            ArgumentOutOfRangeException.ThrowIfLessThan(smtp.Port, 1);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(smtp.Port, 65535);
            ArgumentException.ThrowIfNullOrWhiteSpace(smtp.Username);
            ArgumentException.ThrowIfNullOrWhiteSpace(smtp.Password);
            ArgumentException.ThrowIfNullOrWhiteSpace(smtp.SenderEmail);
            ArgumentException.ThrowIfNullOrWhiteSpace(to);

            using var message = new MimeMessage();
            message.From.Add(new MailboxAddress(smtp.Sender, smtp.SenderEmail));
            message.To.Add(new MailboxAddress(string.Empty, to));
            message.Subject = subject;
            message.Body = new TextPart("html") { Text = createBody(new AccountEmailLinks(frontendOptions.Value.Url)) };

            using var timeout = new CancellationTokenSource(TimeoutMilliseconds);
            using var client = new SmtpClient { Timeout = TimeoutMilliseconds };
            var security = smtp.EnableSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
            await client.ConnectAsync(smtp.Host, smtp.Port, security, timeout.Token);
            client.AuthenticationMechanisms.Remove("XOAUTH2");
            await client.AuthenticateAsync(smtp.Username, smtp.Password, timeout.Token);
            await client.SendAsync(message, timeout.Token);

            // The server has accepted the message. A failed QUIT must not prompt a retry.
            try
            {
                await client.DisconnectAsync(true, timeout.Token);
            }
            catch (Exception error) when (IsDeliveryFailure(error))
            {
                LogFailure(error.GetType().Name, accepted: true);
            }
        }
        catch (Exception error) when (IsDeliveryFailure(error))
        {
            LogFailure(error.GetType().Name, accepted: false);
            throw new AccountEmailException();
        }
    }

    // Never pass transport exceptions to the logger: they may include addresses or server responses.
    private void LogFailure(string failureType, bool accepted)
    {
        if (accepted)
        {
            logger.LogWarning("SMTP disconnect failed after account email acceptance ({FailureType}).", failureType);
        }
        else
        {
            logger.LogError("Account email delivery failed ({FailureType}).", failureType);
        }
    }
}
