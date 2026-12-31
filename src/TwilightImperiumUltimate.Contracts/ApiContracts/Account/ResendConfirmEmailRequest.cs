using System.ComponentModel.DataAnnotations;

namespace TwilightImperiumUltimate.Web.Models.Account;

public class ResendConfirmEmailRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;
}
