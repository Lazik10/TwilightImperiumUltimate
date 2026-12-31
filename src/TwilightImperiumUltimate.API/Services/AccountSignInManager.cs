using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using TwilightImperiumUltimate.Core.Entities.Users;

namespace TwilightImperiumUltimate.API.Services;

internal sealed class AccountSignInManager(
    UserManager<TwilightImperiumUser> users,
    IHttpContextAccessor accessor,
    IUserClaimsPrincipalFactory<TwilightImperiumUser> claimsFactory,
    IOptions<IdentityOptions> options,
    ILogger<AccountSignInManager> logger,
    IAuthenticationSchemeProvider schemes,
    IUserConfirmation<TwilightImperiumUser> confirmation)
    : SignInManager<TwilightImperiumUser>(users, accessor, claimsFactory, options, logger, schemes, confirmation)
{
    public override async Task<Microsoft.AspNetCore.Identity.SignInResult> PasswordSignInAsync(string userName, string password, bool isPersistent, bool lockoutOnFailure)
    {
        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrEmpty(password))
            return Microsoft.AspNetCore.Identity.SignInResult.Failed;

        var identifier = userName.Trim();
        var user = identifier.Contains('@', StringComparison.Ordinal)
            ? await UserManager.FindByEmailAsync(identifier)
            : await UserManager.FindByNameAsync(identifier);

        if (user is null)
            return Microsoft.AspNetCore.Identity.SignInResult.Failed;

        var result = await PasswordSignInAsync(user, password, isPersistent, lockoutOnFailure);
        return result.IsLockedOut || result.IsNotAllowed ? Microsoft.AspNetCore.Identity.SignInResult.Failed : result;
    }
}
