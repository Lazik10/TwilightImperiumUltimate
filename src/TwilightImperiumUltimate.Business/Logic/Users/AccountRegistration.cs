using Microsoft.AspNetCore.Identity;
using TwilightImperiumUltimate.Contracts.ApiContracts.Account;

namespace TwilightImperiumUltimate.Business.Logic.Users;

/// <summary>Creates the Identity account and its initial membership in the caller's transaction.</summary>
public static class AccountRegistration
{
    /// <summary>Skips delivery for confirmed accounts and never sends to a caller-supplied destination.</summary>
    /// <param name="users">Identity account manager.</param>
    /// <param name="email">Address to look up.</param>
    /// <param name="send">Sends confirmation to the stored address or throws on failure.</param>
    /// <returns>The account's confirmation state, or null if no account matched.</returns>
    public static async Task<bool?> ResendConfirmationAsync(UserManager<TwilightImperiumUser> users, string email, Func<TwilightImperiumUser, Task> send)
    {
        ArgumentNullException.ThrowIfNull(users);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentNullException.ThrowIfNull(send);

        var user = await users.FindByEmailAsync(email.Trim());
        if (user is null)
            return null;

        var confirmed = await users.IsEmailConfirmedAsync(user);
        if (!confirmed)
            await send(user);

        return confirmed;
    }

    /// <summary>Sends a password reset only to the stored address of a confirmed account.</summary>
    /// <param name="users">Identity account manager.</param>
    /// <param name="email">Address to look up.</param>
    /// <param name="send">Sends the recovery email or throws on failure.</param>
    /// <returns>True if sent, false if the account is unconfirmed, or null if no account matched.</returns>
    public static async Task<bool?> SendPasswordResetAsync(UserManager<TwilightImperiumUser> users, string email, Func<TwilightImperiumUser, Task> send)
    {
        ArgumentNullException.ThrowIfNull(users);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentNullException.ThrowIfNull(send);

        var user = await users.FindByEmailAsync(email.Trim());
        if (user is null)
            return null;

        var confirmed = await users.IsEmailConfirmedAsync(user);
        if (confirmed)
            await send(user);

        return confirmed;
    }

    /// <summary>Creates a user without assigning any caller-supplied privileges.</summary>
    /// <param name="users">The transactional Identity manager.</param>
    /// <param name="request">Validated registration credentials.</param>
    /// <returns>The Identity result and the user only when both writes succeeded.</returns>
    public static async Task<(IdentityResult Result, TwilightImperiumUser? User)> CreateAsync(UserManager<TwilightImperiumUser> users, RegistrationRequest request)
    {
        ArgumentNullException.ThrowIfNull(users);
        ArgumentNullException.ThrowIfNull(request);

        var user = new TwilightImperiumUser { Email = request.Email.Trim(), UserName = request.UserName.Trim() };
        var result = await users.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            return (result, null);

        result = await users.AddToRoleAsync(user, "User");
        return (result, result.Succeeded ? user : null);
    }
}
