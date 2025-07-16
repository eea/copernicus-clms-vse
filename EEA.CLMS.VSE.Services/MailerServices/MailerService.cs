using System.Net.Mail;
using System.Net;
using EEA.CLMS.VSE.Core.Services.MailerServices;

namespace EEA.CLMS.VSE.Services.MailerServices;

public class MailerService : IMailerService
{
    private readonly IMailerConfigurationService _mailerConfigurationService;
    private readonly ISmtpClient _smtpClient;
    private readonly ILogger<MailerService> _logger;
    public MailerService(IMailerConfigurationService mailerConfigurationService, ISmtpClient smtpClient, ILogger<MailerService> logger)
    {
        _mailerConfigurationService = mailerConfigurationService;
        _logger = logger;
        _smtpClient = smtpClient;
    }

    public async Task<bool> SendEmail(string subject, string body, List<string> recipients)
    {
        return await SendEmail(subject, body, recipients, new List<string>(), new List<string>());
    }

    public async Task<bool> SendEmail(string subject, string body, List<string> recipients, List<string> cc)
    {
        return await SendEmail(subject, body, recipients, cc, new List<string>());

    }

    public async Task<bool> SendEmail(string subject, string body, List<string> recipients, List<string> cc, List<string> bcc)
    {
        var message = new MailMessage();
        message.Subject = subject;
        message.Body = body;
        message.From = new MailAddress(_mailerConfigurationService.From);
        recipients.ForEach(message.To.Add);
        cc.ForEach(message.CC.Add);
        bcc.ForEach(message.Bcc.Add);
        message.IsBodyHtml = true;

        try
        {
            await _smtpClient.SendMailAsync(message);
        }
        catch (Exception ex)
        {
            _logger.LogCritical(ex, ex.Message);
            return false;
        }
        return true;
    }
}
