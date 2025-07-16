using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.Models;

[ExcludeFromCodeCoverage]
public class S3ConnectionDetails
{
    public string AwsRegion { get; set; }
    public string ServiceUrl { get; set; }

    public string BucketName { get; set; }

    public string SecretKey { get; set; }

    public string AccessKey { get; set; }
}
