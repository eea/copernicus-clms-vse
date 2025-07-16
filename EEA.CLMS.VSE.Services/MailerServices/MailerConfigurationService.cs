using EEA.CLMS.VSE.Core.Services.MailerServices;

namespace EEA.CLMS.VSE.Services.MailerServices;

public class MailerConfigurationService : IMailerConfigurationService
{
    public MailerConfigurationService(int port, string host, string from, string user, string pass)
    {
        Port = port;
        Host = host;
        From = from;
        User = user;
        Pass = pass;
    }

    public int Port { get; }
    public string Host { get; }
    public string From { get; }
    public string User { get; }
    public string Pass { get; }
}
