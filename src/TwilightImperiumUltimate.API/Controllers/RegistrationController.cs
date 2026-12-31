using System.Data;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using TwilightImperiumUltimate.API.Email;
using TwilightImperiumUltimate.Business.Logic.Users;
using TwilightImperiumUltimate.Contracts.ApiContracts.Account;
using TwilightImperiumUltimate.Core.Entities.Users;
using TwilightImperiumUltimate.DataAccess.DbContexts.TwilightImperium;
using TwilightImperiumUltimate.Web.Models.Account;

namespace TwilightImperiumUltimate.API.Controllers;

/// <summary>Registers website accounts before attempting email delivery.</summary>
[ApiController]
[Route("register")]
[EnableRateLimiting("account")]
public sealed class RegistrationController(
    UserManager<TwilightImperiumUser> users,
    UserStore<TwilightImperiumUser, IdentityRole, TwilightImperiumDbContext> store,
    SmtpMailer mailer,
    ILogger<RegistrationController> logger) : ControllerBase
{
    /// <summary>Registers an account and requests confirmation.</summary>
    /// <param name="request">The username, email and password.</param>
    /// <param name="cancellationToken">Cancels database work before commit.</param>
    /// <returns>200 for a processed request, or 202 if confirmation must be retried.</returns>
    [HttpPost]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> RegisterAsync(RegistrationRequest request, CancellationToken cancellationToken)
    {
        // DbContexts are transient. Use Identity's own store so both writes share the transaction.
        TwilightImperiumUser? user;
        await using (var transaction = await store.Context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken))
        {
            var registration = await AccountRegistration.CreateAsync(users, request);
            user = registration.User;
            if (user is null)
            {
                var errors = registration.Result.Errors.Select(error => error.Code).ToArray();
                if (errors.Contains(nameof(IdentityErrorDescriber.DuplicateUserName)))
                    return Problem(statusCode: StatusCodes.Status409Conflict, title: "Username unavailable");

                if (errors.Contains(nameof(IdentityErrorDescriber.DuplicateEmail)))
                    return Ok();

                logger.LogWarning("Account creation rejected: {Codes}", errors);
                return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid registration details");
            }

            await transaction.CommitAsync(cancellationToken);
        }

        try
        {
            await SendConfirmationAsync(user);
            return Ok();
        }
        catch (AccountEmailException)
        {
            return Accepted();
        }
        catch (System.Security.Cryptography.CryptographicException exception)
        {
            logger.LogError(exception, "Account saved but confirmation token generation failed");
            return Accepted();
        }
    }

    /// <summary>Checks confirmation status before requesting another email.</summary>
    /// <param name="request">Email address to look up.</param>
    /// <returns>Whether confirmation was already complete or a message was submitted.</returns>
    [HttpPost("~/resendConfirmationEmail")]
    [AllowAnonymous]
    [ProducesResponseType<ResendConfirmEmailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ResendConfirmEmailResponse>> ResendConfirmationAsync(ResendConfirmEmailRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        try
        {
            var confirmed = await AccountRegistration.ResendConfirmationAsync(users, request.Email, SendConfirmationAsync);
            if (confirmed is null)
                return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Unable to process confirmation request");

            return Ok(new ResendConfirmEmailResponse { Success = true, AlreadyConfirmed = confirmed.Value });
        }
        catch (AccountEmailException)
        {
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Confirmation email could not be sent");
        }
        catch (System.Security.Cryptography.CryptographicException exception)
        {
            logger.LogError(exception, "Confirmation token generation failed during resend");
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Confirmation email could not be sent");
        }
    }

    /// <summary>Sends a password reset email and reports why it could not be sent.</summary>
    /// <param name="request">Email address to look up.</param>
    /// <returns>Success after SMTP acceptance, otherwise a status identifying the failure.</returns>
    [HttpPost("~/forgotPassword")]
    [AllowAnonymous]
    [ProducesResponseType<ResendPasswordRecoveryEmailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ResendPasswordRecoveryEmailResponse>> ForgotPasswordAsync(ResendPasswordRecoveryEmailRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        try
        {
            var sent = await AccountRegistration.SendPasswordResetAsync(users, request.Email, SendPasswordResetEmailAsync);
            return sent switch
            {
                null => Problem(statusCode: StatusCodes.Status404NotFound, title: "Account not found"),
                false => Problem(statusCode: StatusCodes.Status409Conflict, title: "Account not confirmed"),
                true => Ok(new ResendPasswordRecoveryEmailResponse { Success = true }),
            };
        }
        catch (AccountEmailException)
        {
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Password recovery email could not be sent");
        }
        catch (System.Security.Cryptography.CryptographicException exception)
        {
            logger.LogError(exception, "Password reset token generation failed");
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Password recovery email could not be sent");
        }
    }

    private async Task SendPasswordResetEmailAsync(TwilightImperiumUser user)
    {
        var token = await users.GeneratePasswordResetTokenAsync(user);
        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        await mailer.SendPasswordResetCodeAsync(user, user.Email!, code);
    }

    private async Task SendConfirmationAsync(TwilightImperiumUser user)
    {
        var token = await users.GenerateEmailConfirmationTokenAsync(user);
        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        await mailer.SendRegistrationConfirmationAsync(user, code);
    }
}
