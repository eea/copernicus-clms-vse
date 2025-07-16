using EEA.CLMS.VSE.Core.Services.MailerServices;
using EEA.CLMS.VSE.Data.Core.Entities;
using Microsoft.AspNetCore.Identity;

namespace EEA.CLMS.VSE.Web.Authentication;

/// <summary>
/// This class is necessary for .NET Identity to function, but unused. Emails should be handled by VseMailerService
/// </summary>
public sealed class IdentityEmailSender : IEmailSender<AspNetUser>
{
    private readonly IMailerService _mailerService;
    public IdentityEmailSender(IMailerService mailerService)
    {
        _mailerService = mailerService;
    }

    public async Task SendConfirmationLinkAsync(AspNetUser user, string email, string confirmationLink)
    {
        throw new NotImplementedException();
    }

    public async Task SendPasswordResetLinkAsync(AspNetUser user, string email, string resetLink)
    {
        throw new NotImplementedException();
    }

    public async Task SendPasswordResetCodeAsync(AspNetUser user, string email, string resetCode)
    {
        throw new NotImplementedException();
    }
}
