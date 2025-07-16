namespace EEA.CLMS.VSE.Core.Services.FileServices;

public interface IS3FileConfigurationService
{
    public string AwsRegion { get; }
    public string ServiceUrl { get; }
    public string BucketName { get; }
    public string AccessKey { get; }
    public string SecretKey { get; }
}
