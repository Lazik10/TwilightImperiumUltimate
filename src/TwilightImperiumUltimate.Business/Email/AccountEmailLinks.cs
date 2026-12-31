using System.Collections.Specialized;
using System.Net;
using System.Web;

namespace TwilightImperiumUltimate.Business.Email;

/// <summary>Builds HTML anchors using only the configured frontend as the destination.</summary>
public sealed class AccountEmailLinks
{
    private readonly string _baseUrl;

    /// <summary>Accepts an HTTPS frontend base URL, or HTTP for local development.</summary>
    public AccountEmailLinks(Uri frontend)
    {
        ArgumentNullException.ThrowIfNull(frontend);

        if (frontend is not { IsAbsoluteUri: true } ||
            (frontend.Scheme != Uri.UriSchemeHttps && !(frontend.Scheme == Uri.UriSchemeHttp && frontend.IsLoopback)) ||
            frontend.UserInfo.Length != 0 || frontend.Query.Length != 0 || frontend.Fragment.Length != 0)
        {
            throw new ArgumentException("Invalid frontend URL.", nameof(frontend));
        }

        _baseUrl = frontend.AbsoluteUri.TrimEnd('/');
    }

    /// <summary>Extracts only the required values from Identity's HTML-encoded confirmation URL.</summary>
    public string ConfirmationFromLink(string link)
    {
        var query = ReadQuery(link);
        return Confirmation(Required(query, "userId"), Required(query, "code"));
    }

    /// <summary>Builds a registration anchor from the user ID and Base64Url code.</summary>
    public string Confirmation(string userId, string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        var query = $"userId={Uri.EscapeDataString(userId)}&code={Uri.EscapeDataString(code)}";
        return Anchor($"confirmEmail?{query}", "Click here to confirm your email");
    }

    /// <summary>Extracts the reset code without forwarding the supplied URL.</summary>
    public string PasswordResetFromLink(string link) => PasswordReset(Required(ReadQuery(link), "code"));

    /// <summary>Builds a password reset anchor from the unescaped code.</summary>
    public string PasswordReset(string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        return Anchor($"password-reset?code={Uri.EscapeDataString(code)}", "Click here to reset your password");
    }

    private static NameValueCollection ReadQuery(string link)
    {
        if (!Uri.TryCreate(WebUtility.HtmlDecode(link), UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new FormatException("Invalid account link.");
        }

        return HttpUtility.ParseQueryString(uri.Query);
    }

    private static string Required(NameValueCollection query, string key) =>
        query.GetValues(key) is [string value] ? value : throw new FormatException("Invalid account link parameters.");

    private string Anchor(string path, string label)
    {
        var href = WebUtility.HtmlEncode($"{_baseUrl}/account/{path}");
        return $"<a href=\"{href}\">{label}</a>";
    }
}
