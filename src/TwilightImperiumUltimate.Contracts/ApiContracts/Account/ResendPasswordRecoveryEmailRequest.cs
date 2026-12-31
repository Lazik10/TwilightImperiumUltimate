namespace TwilightImperiumUltimate.Web.Models.Account;

public class ResendPasswordRecoveryEmailRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.EmailAddress]
    [System.ComponentModel.DataAnnotations.MaxLength(256)]
    public string Email { get; set; } = string.Empty;
}
