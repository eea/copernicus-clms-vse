namespace EEA.CLMS.VSE.Core.Services.MailerServices;

public interface IMailerConfigurationService
{
    public int Port { get; }
    public string Host { get; }
    public string From { get; }

    //network credentials
    public string User { get; }
    public string Pass { get; }
}
