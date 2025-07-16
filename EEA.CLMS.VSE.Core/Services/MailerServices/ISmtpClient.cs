using System.Net.Mail;

namespace EEA.CLMS.VSE.Core.Services.MailerServices;

public interface ISmtpClient : IDisposable
{
    Task SendMailAsync(MailMessage mailMessage);
}
