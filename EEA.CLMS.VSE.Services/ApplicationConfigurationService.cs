namespace EEA.CLMS.VSE.Services;

public class ApplicationConfigurationService : IApplicationConfigurationService
{
    public ApplicationConfigurationService(string rootUri)
    {
        RootUri = rootUri;
    }

    public string RootUri { get; }
}
