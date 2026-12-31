namespace TwilightImperiumUltimate.Web.Models.Account;

public class LoginModel
{
    public string Email { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
