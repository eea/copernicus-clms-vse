using System.ComponentModel;
using System.Net.Mail;
using AutoFixture;
using AutoFixture.AutoNSubstitute;
using EEA.CLMS.VSE.Core.Services.MailerServices;
using EEA.CLMS.VSE.Core.Tests;
using EEA.CLMS.VSE.Services.MailerServices;
using EEA.CLMS.VSE.Services.Tests.Fixtures;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json.Linq;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace EEA.CLMS.VSE.Services.Tests.MailerServices;

[Collection(nameof(TestContainerCollection))]
public class MailerServiceTests
{
    private readonly IFixture _fixture;
    private readonly IMailerConfigurationService _mailerConfigurationService;
    private readonly ISmtpClient _smtpClient;
    private MailerService _mailerService;
    public MailerServiceTests(TestContainerFixture testContainerFixture)
    {
        _fixture = new Fixture().Customize(new AutoNSubstituteCustomization());
        _mailerConfigurationService = _fixture.Freeze<IMailerConfigurationService>();
        _smtpClient = _fixture.Freeze<ISmtpClient>();
        _mailerService = _fixture.Create<MailerService>();

        _mailerConfigurationService.Port.Returns(testContainerFixture.SmtpPort);
        _mailerConfigurationService.Host.Returns("localhost");
        _mailerConfigurationService.From.Returns("test@test");
        _mailerConfigurationService.User.Returns("test");
        _mailerConfigurationService.Pass.Returns("test");
    }

    [Fact]
    [Description("Ensures that email sends successfully")]
    public async Task EnsureSendSuccess()
    {
        // Arrange
        _smtpClient.SendMailAsync(Arg.Any<MailMessage>()).Returns(Task.CompletedTask);

        // Act
        var emailSentSuccess = await _mailerService.SendEmail("Success Test", "test", 
            new List<string> { "testTo@test" });

        // Assert
        Assert.True(emailSentSuccess);
    }

    [Fact]
    [Description("Ensures that email sender fails")]
    public async Task EnsureSendFails()
    {
        // Arrange
        _smtpClient.SendMailAsync(Arg.Any<MailMessage>()).Throws(new Exception());

        // Act
        var emailSentSuccess = await _mailerService.SendEmail("Success Test", "test",
            new List<string> { "testTo@test" });

        // Assert
        Assert.False(emailSentSuccess);
    }
    [Fact]
    [Description("Ensures that email sends successfully")]
    public async Task EnsureSendSuccessCC()
    {
        // Arrange
        _smtpClient.SendMailAsync(Arg.Any<MailMessage>()).Returns(Task.CompletedTask);

        // Act
        var emailSentSuccess = await _mailerService.SendEmail("Success Test", "test",
            new List<string> { "testTo@test" },
            new List<string> { "testCC@test" });

        // Assert
        Assert.True(emailSentSuccess);
    }

    [Fact]
    [Description("Ensures that email sender fails")]
    public async Task EnsureSendFailsCC()
    {
        // Arrange
        _smtpClient.SendMailAsync(Arg.Any<MailMessage>()).Throws(new Exception());

        // Act
        var emailSentSuccess = await _mailerService.SendEmail("Success Test", "test",
            new List<string> { "testTo@test" },
            new List<string> { "testCC@test" });

        // Assert
        Assert.False(emailSentSuccess);
    }

    [Fact]
    [Description("Ensures that email sends successfully")]
    public async Task EnsureSendSuccessBCC()
    {
        // Arrange
        _smtpClient.SendMailAsync(Arg.Any<MailMessage>()).Returns(Task.CompletedTask);

        // Act
        var emailSentSuccess = await _mailerService.SendEmail("Success Test", "test",
            new List<string> { "testTo@test" },
            new List<string> { "testCC@test" },
            new List<string> { "testBCC@test" });

        // Assert
        Assert.True(emailSentSuccess);
    }

    [Fact]
    [Description("Ensures that email sender fails")]
    public async Task EnsureSendFailsBCC()
    {
        // Arrange
        _smtpClient.SendMailAsync(Arg.Any<MailMessage>()).Throws(new Exception());

        // Act
        var emailSentSuccess = await _mailerService.SendEmail("Success Test", "test",
            new List<string> { "testTo@test" },
            new List<string> { "testCC@test" },
            new List<string> { "testBCC@test" });

        // Assert
        Assert.False(emailSentSuccess);
    }
}
