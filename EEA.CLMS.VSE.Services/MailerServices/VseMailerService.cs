using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using EEA.CLMS.VSE.Core.Services.MailerServices;
using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Services.MailerServices;

public class VseMailerService : IVseMailerService
{
    private readonly IMailerService _mailerService;
    private readonly IApplicationConfigurationService _applicationConfigurationService;
    private readonly UserManager<AspNetUser> _userManager;
    public VseMailerService(IMailerService mailerService, IApplicationConfigurationService applicationConfigurationService, UserManager<AspNetUser> userManager)
    {
        _mailerService = mailerService;
        _applicationConfigurationService = applicationConfigurationService;
        _userManager = userManager;
    }
    public async Task<bool> SendAccountCreatedEmail(string recipientId, string? creatorEmail = null)
    {
        var user = await _userManager.FindByIdAsync(recipientId);
        var code = await _userManager.GeneratePasswordResetTokenAsync(user);
        code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
        var callbackUri = $"{_applicationConfigurationService.RootUri}/Account/ResetPassword?code={code}";
        var loginUri = _applicationConfigurationService.RootUri + "/Account/Login";
        var subject = "Welcome to CLMS EEA - Confirm your account";

        var bodySb = new StringBuilder();
        string emailHeader = await File.ReadAllTextAsync($"{Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)}/EmailHeader.html");
        bodySb.AppendLine(emailHeader);

        bodySb.AppendLine($@"<tr><td class='text'>Hi {user.Name ?? user.UserName},</td></tr>");
        bodySb.AppendLine($"<tr><td class='text'>An account has been created for you. You can <a href='{HtmlEncoder.Default.Encode(callbackUri)}'>click here</a> to finish setting up your account. This link will only work for 24 hours.</td></tr>");
        bodySb.AppendLine($"<tr><td class='text'>Alternatively, you can use Microsoft Entra to sign in <a href='{HtmlEncoder.Default.Encode(loginUri)}'>here</a>.</td></tr>");

        string emailFooter = await File.ReadAllTextAsync($"{Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)}/EmailFooter.html");
        emailFooter = emailFooter.Replace("#BaseUrl", _applicationConfigurationService.RootUri);
        bodySb.AppendLine(emailFooter);

        if (creatorEmail != null)
        {
            return await _mailerService.SendEmail(subject, bodySb.ToString(), [user.Email], new List<string>(), [creatorEmail]);
        }
        else
        {
            return await _mailerService.SendEmail(subject, bodySb.ToString(), [user.Email]);
        }
    }

    public async Task<bool> SendConfirmationEmail(string recipientId)
    {
        var user = await _userManager.FindByIdAsync(recipientId);
        var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
        var callbackUri = $"{_applicationConfigurationService.RootUri}/Account/ConfirmEmail?code={code}&userId={recipientId}";
        var loginUri = _applicationConfigurationService.RootUri + "/Account/Login";
        var subject = "CLMS EEA - Confirm your email";

        var bodySb = new StringBuilder();
        string emailHeader = await File.ReadAllTextAsync($"{Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)}/EmailHeader.html");
        bodySb.AppendLine(emailHeader);

        bodySb.AppendLine($@"<tr><td class='text'>Hi {user.Name ?? user.UserName},</td></tr>");
        bodySb.AppendLine($"<tr><td class='text'>Please confirm your account by <a href='{HtmlEncoder.Default.Encode(callbackUri)}'>clicking here</a>.</td></tr>");

        string emailFooter = await File.ReadAllTextAsync($"{Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)}/EmailFooter.html");
        emailFooter = emailFooter.Replace("#BaseUrl", _applicationConfigurationService.RootUri);
        bodySb.AppendLine(emailFooter);
        
        return await _mailerService.SendEmail(subject, bodySb.ToString(), [user.Email]);
    }

    public async Task<bool> SendEmailChangedEmail(string recipientId, string newEmail)
    {
        var user = await _userManager.FindByIdAsync(recipientId);
        var code = await _userManager.GenerateChangeEmailTokenAsync(user, newEmail);
        code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
        var callbackUri = $"{_applicationConfigurationService.RootUri}/Account/ConfirmEmailChange?code={code}&userId={recipientId}&email={newEmail}";
        var loginUri = _applicationConfigurationService.RootUri + "/Account/Login";
        var subject = "CLMS EEA - Confirm your new email";

        var bodySb = new StringBuilder();
        string emailHeader = await File.ReadAllTextAsync($"{Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)}/EmailHeader.html");
        bodySb.AppendLine(emailHeader);

        bodySb.AppendLine($@"<tr><td class='text'>Hi {user.Name ?? user.UserName},</td></tr>");
        bodySb.AppendLine($"<tr><td class='text'>Please confirm your new email address by <a href='{HtmlEncoder.Default.Encode(callbackUri)}'>clicking here</a>.</td></tr>");

        string emailFooter = await File.ReadAllTextAsync($"{Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)}/EmailFooter.html");
        emailFooter = emailFooter.Replace("#BaseUrl", _applicationConfigurationService.RootUri);
        bodySb.AppendLine(emailFooter);

        return await _mailerService.SendEmail(subject, bodySb.ToString(), [newEmail]);
    }

    public async Task<bool> SendPasswordResetEmail(string recipientId)
    {
        var user = await _userManager.FindByIdAsync(recipientId);
        var code = await _userManager.GeneratePasswordResetTokenAsync(user);
        code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
        var callbackUri = $"{_applicationConfigurationService.RootUri}/Account/ResetPassword?code={code}";
        var loginUri = _applicationConfigurationService.RootUri + "/Account/Login";
        var subject = "CLMS EEA - Reset your password";

        var bodySb = new StringBuilder();
        string emailHeader = await File.ReadAllTextAsync($"{Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)}/EmailHeader.html");
        bodySb.AppendLine(emailHeader);

        bodySb.AppendLine($@"<tr><td class='text'>Hi {user.Name ?? user.UserName},</td></tr>");
        bodySb.AppendLine($"<tr><td class='text'>Please reset your password by <a href='{HtmlEncoder.Default.Encode(callbackUri)}'>clicking here</a>.</td></tr>");

        string emailFooter = await File.ReadAllTextAsync($"{Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)}/EmailFooter.html");
        emailFooter = emailFooter.Replace("#BaseUrl", _applicationConfigurationService.RootUri);
        bodySb.AppendLine(emailFooter);

        return await _mailerService.SendEmail(subject, bodySb.ToString(), [user.Email]);
    }
}
