namespace TwilightImperiumUltimate.Web.Models.Account;

public class RegistrationModel
{
    public string UserName { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

    public string Email { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    [System.Text.Json.Serialization.JsonIgnore]
    public string ConfirmPassword { get; set; } = string.Empty;
}
