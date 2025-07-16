using System.ComponentModel;
using System.Net.Mail;
using AutoFixture;
using AutoFixture.AutoNSubstitute;
using EEA.CLMS.VSE.Core.Services.MailerServices;
using EEA.CLMS.VSE.Core.Tests;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Services.MailerServices;
using EEA.CLMS.VSE.Services.Tests.Fixtures;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Newtonsoft.Json.Linq;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace EEA.CLMS.VSE.Services.Tests.MailerServices;

[Collection(nameof(TestContainerCollection))]
public class VseMailerServiceTests
{
    private readonly IFixture _fixture;
    private readonly IMailerService _mailerService;
    private readonly UserManager<AspNetUser> _userManager;
    private VseMailerService _vseMailerService;
    public VseMailerServiceTests(TestContainerFixture testContainerFixture)
    {
        _fixture = new Fixture().Customize(new AutoNSubstituteCustomization());
        _mailerService = _fixture.Freeze<IMailerService>();
        _userManager = Substitute.For<UserManager<AspNetUser>>(
            Substitute.For<IUserStore<AspNetUser>>(),
            null, null, null, null, null, null, null, null);
        _fixture.Register(() => _userManager);
        _vseMailerService = _fixture.Create<VseMailerService>();
    }

    [Fact]
    [Description("Ensures that email sends successfully")]
    public async Task EnsureSendAccountCreatedEmailSuccess()
    {
        // Arrange
        var recipient = _fixture.Create<AspNetUser>();
        _userManager.FindByIdAsync(recipient.Id).Returns(recipient);
        _userManager.GeneratePasswordResetTokenAsync(recipient).Returns("Test");

        // Act
        var emailSentSuccess = await _vseMailerService.SendAccountCreatedEmail(recipient.Id);

        // Assert
        await _mailerService.Received(1).SendEmail("Welcome to CLMS EEA - Confirm your account", Arg.Any<string>(),
            Arg.Is<List<string>>(x => x.Single() == recipient.Email));
    }

    [Fact]
    [Description("Ensures that email sends successfully")]
    public async Task EnsureSendAccountCreatedEmailWithCreatorSuccess()
    {
        // Arrange
        var recipient = _fixture.Create<AspNetUser>();
        _userManager.FindByIdAsync(recipient.Id).Returns(recipient);
        _userManager.GeneratePasswordResetTokenAsync(recipient).Returns("Test");
        var creatorEmail = _fixture.Create<string>();

        // Act
        var emailSentSuccess = await _vseMailerService.SendAccountCreatedEmail(recipient.Id, creatorEmail);

        // Assert
        await _mailerService.Received(1).SendEmail("Welcome to CLMS EEA - Confirm your account", Arg.Any<string>(),
           Arg.Is<List<string>>(x => x.Single() == recipient.Email),
            Arg.Is<List<string>>(x => !x.Any()),
           Arg.Is<List<string>>(x => x.Single() == creatorEmail));
    }

    [Fact]
    [Description("Ensures that email sends successfully")]
    public async Task EnsureSendConfirmationEmailSuccess()
    {
        // Arrange
        var recipient = _fixture.Create<AspNetUser>();
        _userManager.FindByIdAsync(recipient.Id).Returns(recipient);
        _userManager.GenerateEmailConfirmationTokenAsync(recipient).Returns("Test");

        // Act
        var emailSentSuccess = await _vseMailerService.SendConfirmationEmail(recipient.Id);

        // Assert
        await _mailerService.Received(1).SendEmail("CLMS EEA - Confirm your email", Arg.Any<string>(),
            Arg.Is<List<string>>(x => x.Single() == recipient.Email));
    }

    [Fact]
    [Description("Ensures that email sends successfully")]
    public async Task EnsureEmailChangedSuccess()
    {
        // Arrange
        var recipient = _fixture.Create<AspNetUser>();
        var newEmail = _fixture.Create<string>();
        _userManager.FindByIdAsync(recipient.Id).Returns(recipient);
        _userManager.GenerateChangeEmailTokenAsync(recipient, newEmail).Returns("Test");

        // Act
        var emailSentSuccess = await _vseMailerService.SendEmailChangedEmail(recipient.Id, newEmail);

        // Assert
        await _mailerService.Received(1).SendEmail("CLMS EEA - Confirm your new email", Arg.Any<string>(),
            Arg.Is<List<string>>(x => x.Single() == newEmail));
    }

    [Fact]
    [Description("Ensures that email sends successfully")]
    public async Task EnsureSendPasswordResetEmailSuccess()
    {
        // Arrange
        var recipient = _fixture.Create<AspNetUser>();
        _userManager.FindByIdAsync(recipient.Id).Returns(recipient);
        _userManager.GeneratePasswordResetTokenAsync(recipient).Returns("Test");

        // Act
        var emailSentSuccess = await _vseMailerService.SendPasswordResetEmail(recipient.Id);

        // Assert
        await _mailerService.Received(1).SendEmail("CLMS EEA - Reset your password", Arg.Any<string>(),
            Arg.Is<List<string>>(x => x.Single() == recipient.Email));
    }
}
