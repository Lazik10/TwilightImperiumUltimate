namespace TwilightImperiumUltimate.Web.Models.Account;

public class ResendConfirmationEmailCodeModel
{
    public string Email { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
}
