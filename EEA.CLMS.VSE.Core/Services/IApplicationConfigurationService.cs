using EEA.CLMS.VSE.Core.ServiceData;

/// <summary>
/// Suitable for environment variables with no other sensible place to go.
/// </summary>
public interface IApplicationConfigurationService
{
    public string RootUri { get; }
}
