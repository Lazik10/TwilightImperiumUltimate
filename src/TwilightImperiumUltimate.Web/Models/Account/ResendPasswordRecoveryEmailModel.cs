namespace TwilightImperiumUltimate.Web.Models.Account;

public class ResendPasswordRecoveryEmailModel
{
    public string Email { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
}
