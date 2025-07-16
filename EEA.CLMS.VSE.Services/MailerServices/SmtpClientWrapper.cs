using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Mail;
using EEA.CLMS.VSE.Core.Services.MailerServices;

namespace EEA.CLMS.VSE.Services.MailerServices;

[ExcludeFromCodeCoverage]
public class SmtpClientWrapper : ISmtpClient
{
    private bool disposed;
    private readonly SmtpClient smtpClient;
    public SmtpClientWrapper(IMailerConfigurationService mailerConfigurationService)
    {
        smtpClient = new SmtpClient(mailerConfigurationService.Host, mailerConfigurationService.Port)
        {
            Credentials = new NetworkCredential(mailerConfigurationService.User, mailerConfigurationService.Pass),
            EnableSsl = true
        };
    }

    public Task SendMailAsync(MailMessage mailMessage)
    {
        CheckDisposed();
        return smtpClient.SendMailAsync(mailMessage);
    }

    ~SmtpClientWrapper()
    {
        Dispose(false);
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposed)
        {
            if (disposing)
            {
                smtpClient?.Dispose();
            }
            disposed = true;
        }
    }

    protected void CheckDisposed()
    {
        if (disposed)
        {
            throw new ObjectDisposedException(nameof(SmtpClientWrapper));
        }
    }
}
