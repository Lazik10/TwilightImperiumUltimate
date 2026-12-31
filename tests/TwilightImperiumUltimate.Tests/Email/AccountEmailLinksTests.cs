using TwilightImperiumUltimate.Business.Email;
using Xunit;

namespace TwilightImperiumUltimate.Tests.Email;

public class AccountEmailLinksTests
{
    private readonly AccountEmailLinks _links = new(new Uri("https://frontend.example/app"));

    [Fact]
    public void ConfirmationFromLink_EncodedIdentityUrl_RebuildsOnlyTrustedParameters()
    {
        const string link = "https://other.example/api/confirmEmail?userId=a%26b&amp;code=x%2By%2F%3D&amp;next=bad#ignored";

        Assert.Equal(
            "<a href=\"https://frontend.example/app/account/confirmEmail?userId=a%26b&amp;code=x%2By%2F%3D\">Click here to confirm your email</a>",
            _links.ConfirmationFromLink(link));
    }

    [Fact]
    public void Confirmation_RegistrationCode_MatchesEncodedIdentityLink()
    {
        Assert.Equal(
            _links.ConfirmationFromLink("https://localhost/confirmEmail?userId=123&amp;code=Ab-_09"),
            _links.Confirmation("123", "Ab-_09"));
    }

    [Fact]
    public void PasswordReset_SpecialCharacters_EscapesCodeOnceForBothInputs()
    {
        const string expected = "<a href=\"https://frontend.example/app/account/password-reset?code=%22%26%2B%25\">Click here to reset your password</a>";

        Assert.Equal(expected, _links.PasswordReset("\"&+%"));
        Assert.Equal(expected, _links.PasswordResetFromLink("https://other.example/?x=y&amp;code=%22%26%2B%25"));
    }

    [Theory]
    [InlineData("/confirmEmail?userId=a&code=b")]
    [InlineData("https://localhost/confirmEmail?userId=a")]
    [InlineData("https://localhost/confirmEmail?userId=a&code=b&code=c")]
    public void ConfirmationFromLink_InvalidInput_RejectsLink(string link)
    {
        Assert.Throws<FormatException>(() => _links.ConfirmationFromLink(link));
    }

    [Theory]
    [InlineData("http://frontend.example")]
    [InlineData("https://frontend.example/?redirect=other")]
    [InlineData("https://user@frontend.example")]
    public void Constructor_InvalidFrontend_RejectsDestination(string frontend)
    {
        Assert.Throws<ArgumentException>(() => new AccountEmailLinks(new Uri(frontend)));
    }
}
