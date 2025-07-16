using EEA.CLMS.VSE.Core.Services.FileServices;

namespace EEA.CLMS.VSE.Services.FileServices;

public class S3FileConfigurationService : IS3FileConfigurationService
{
    public S3FileConfigurationService(string awsRegion, string serviceUrl, string accessKey, string secretKey, string bucketName)
    {
        AwsRegion = awsRegion;
        BucketName = bucketName;
        ServiceUrl = serviceUrl;
        AccessKey = accessKey;
        SecretKey = secretKey;
    }

    public string AwsRegion { get; }
    public string ServiceUrl { get; }
    public string BucketName { get; }
    public string AccessKey { get; }
    public string SecretKey { get; }
}
