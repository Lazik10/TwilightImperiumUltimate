using System.ComponentModel.DataAnnotations;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Moq;
using TwilightImperiumUltimate.Business.Logic.Users;
using TwilightImperiumUltimate.Contracts.ApiContracts.Account;
using TwilightImperiumUltimate.Core.Entities.Users;
using Xunit;

namespace TwilightImperiumUltimate.Tests.Users;

public sealed class AccountRegistrationTests
{
    [Theory]
    [InlineData("player_1", true)]
    [InlineData("", false)]
    [InlineData("player@example.org", false)]
    [InlineData("player name", false)]
    public void RegistrationRequest_ValidatesUserName(string name, bool expected)
    {
        var request = NewRequest(name);

        Validator.TryValidateObject(request, new ValidationContext(request), null, true).Should().Be(expected);
    }

    [Fact]
    public async Task CreateAsync_PersistsChosenNameAndAssignsOnlyDefaultRole()
    {
        var users = CreateManager();
        var request = NewRequest("player_1");
        users.Setup(x => x.CreateAsync(It.Is<TwilightImperiumUser>(u => u.UserName == request.UserName && u.Email == request.Email), request.Password))
            .ReturnsAsync(IdentityResult.Success);
        users.Setup(x => x.AddToRoleAsync(It.IsAny<TwilightImperiumUser>(), "User")).ReturnsAsync(IdentityResult.Success);

        var registration = await AccountRegistration.CreateAsync(users.Object, request);

        registration.Result.Succeeded.Should().BeTrue();
        registration.User!.EmailConfirmed.Should().BeFalse();
        users.Verify(x => x.AddToRoleAsync(registration.User, "User"), Times.Once);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CreateAsync_FailedWrite_DoesNotReturnAnAccountForConfirmation(bool creationFails)
    {
        var users = CreateManager();
        var failure = IdentityResult.Failed(new IdentityError { Code = "Rejected" });
        users.Setup(x => x.CreateAsync(It.IsAny<TwilightImperiumUser>(), It.IsAny<string>())).ReturnsAsync(creationFails ? failure : IdentityResult.Success);
        users.Setup(x => x.AddToRoleAsync(It.IsAny<TwilightImperiumUser>(), "User")).ReturnsAsync(failure);

        var registration = await AccountRegistration.CreateAsync(users.Object, NewRequest("player_1"));

        registration.Result.Should().BeSameAs(failure);
        registration.User.Should().BeNull();
        users.Verify(x => x.AddToRoleAsync(It.IsAny<TwilightImperiumUser>(), "User"), creationFails ? Times.Never() : Times.Once());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ResendConfirmationAsync_WhenAccountExists_ShouldSendOnlyIfUnconfirmed(bool confirmed)
    {
        var users = CreateManager();
        var user = new TwilightImperiumUser { Email = "player@example.org" };
        users.Setup(x => x.FindByEmailAsync("player@example.org")).ReturnsAsync(user);
        users.Setup(x => x.IsEmailConfirmedAsync(user)).ReturnsAsync(confirmed);
        var send = new Mock<Func<TwilightImperiumUser, Task>>();

        var result = await AccountRegistration.ResendConfirmationAsync(users.Object, " player@example.org ", send.Object);

        result.Should().Be(confirmed);
        users.Verify(x => x.IsEmailConfirmedAsync(user), Times.Once);
        send.Verify(x => x(user), confirmed ? Times.Never() : Times.Once());
    }

    [Fact]
    public async Task ResendConfirmationAsync_WhenMissing_ShouldNotSend()
    {
        var users = CreateManager();
        var send = new Mock<Func<TwilightImperiumUser, Task>>();

        var result = await AccountRegistration.ResendConfirmationAsync(users.Object, "missing@example.org", send.Object);

        result.Should().BeNull();
        send.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ResendConfirmationAsync_WhenDeliveryFails_ShouldPropagateFailure()
    {
        var users = CreateManager();
        users.Setup(x => x.FindByEmailAsync("player@example.org")).ReturnsAsync(new TwilightImperiumUser());

        await Assert.ThrowsAsync<TimeoutException>(() => AccountRegistration.ResendConfirmationAsync(
            users.Object, "player@example.org", _ => Task.FromException(new TimeoutException())));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SendPasswordResetAsync_WhenAccountExists_ShouldSendOnlyIfConfirmed(bool confirmed)
    {
        var users = CreateManager();
        var user = new TwilightImperiumUser { Email = "player@example.org" };
        users.Setup(x => x.FindByEmailAsync("player@example.org")).ReturnsAsync(user);
        users.Setup(x => x.IsEmailConfirmedAsync(user)).ReturnsAsync(confirmed);
        var send = new Mock<Func<TwilightImperiumUser, Task>>();

        var result = await AccountRegistration.SendPasswordResetAsync(users.Object, " player@example.org ", send.Object);

        result.Should().Be(confirmed);
        send.Verify(x => x(user), confirmed ? Times.Once() : Times.Never());
    }

    [Fact]
    public async Task SendPasswordResetAsync_WhenMissing_ShouldNotSend()
    {
        var users = CreateManager();
        var send = new Mock<Func<TwilightImperiumUser, Task>>();

        var result = await AccountRegistration.SendPasswordResetAsync(users.Object, "missing@example.org", send.Object);

        result.Should().BeNull();
        send.VerifyNoOtherCalls();
    }

    private static RegistrationRequest NewRequest(string name) => new() { UserName = name, Email = "person@example.org", Password = "Example1!" };

    private static Mock<UserManager<TwilightImperiumUser>> CreateManager() =>
        new(Mock.Of<IUserStore<TwilightImperiumUser>>(), null!, null!, null!, null!, null!, null!, null!, null!);
}
