using System.ComponentModel;
using EEA.CLMS.VSE.Services.FileServices;

namespace EEA.CLMS.VSE.Services.Tests.FileServices;

public class S3FileConfigurationServiceTests
{
    [Fact]
    [Description("Ensures that all the parameters passed in match those of the expected public properties")]
    public void EnsurePropertiesValid()
    {
        // arrange
        string serviceUrl = Guid.NewGuid().ToString();
        string accessKey = Guid.NewGuid().ToString();
        string secretKey = Guid.NewGuid().ToString();
        string bucketName = Guid.NewGuid().ToString();
        string awsRegion = Guid.NewGuid().ToString();

        // act
        var s3Config = new S3FileConfigurationService(awsRegion, serviceUrl, accessKey, secretKey, bucketName);

        // assert
        Assert.Equal(awsRegion, s3Config.AwsRegion);
        Assert.Equal(serviceUrl, s3Config.ServiceUrl);
        Assert.Equal(accessKey, s3Config.AccessKey);
        Assert.Equal(secretKey, s3Config.SecretKey);
        Assert.Equal(bucketName, s3Config.BucketName);
    }
}
