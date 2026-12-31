using System.ComponentModel.DataAnnotations;

namespace TwilightImperiumUltimate.Contracts.ApiContracts.Account;

/// <summary>Credentials for a new website account. Role assignment is server-only.</summary>
public sealed class RegistrationRequest
{
    /// <summary>Gets the public login name, distinct from the email address.</summary>
    [Required]
    [RegularExpression(@"[a-zA-Z0-9._+\-]{1,256}")]
    public required string UserName { get; init; }

    /// <summary>Gets the address to confirm.</summary>
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public required string Email { get; init; }

    /// <summary>Gets the password for Identity validation and hashing.</summary>
    [Required]
    public required string Password { get; init; }
}
