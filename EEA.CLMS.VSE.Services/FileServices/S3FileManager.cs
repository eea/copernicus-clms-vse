using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text;
using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;

namespace EEA.CLMS.VSE.Services.FileServices;

/// <summary>
/// Implementation for managing objects in S3 containers
/// </summary>
public class S3FileManager : IS3FileManager
{
    private readonly ILogger<S3FileManager> _logger;
    private IAmazonS3? _s3Client;
    private bool _isInitalised;

    public S3FileManager(ILogger<S3FileManager> logger)
    {
        _logger = logger;
        _isInitalised = false;
    }

    public async Task<bool> SaveFileAsync(string bucketName, string objectName, string localPath)
    {
        if (!_isInitalised || _s3Client == null)
        {
            throw new InvalidOperationException("Init has not been ran on this instance");
        }

        // Create a GetObject request
        var request = new GetObjectRequest
        {
            BucketName = bucketName,
            Key = objectName
        };

        // Issue request and remember to dispose of the response
        try
        {
            using var response = await _s3Client.GetObjectAsync(request);

            // Save object to local file
            await response.WriteResponseStreamToFileAsync($"{localPath}\\{objectName}", false, CancellationToken.None);
            return response.HttpStatusCode == HttpStatusCode.OK;
        }
        catch (AmazonS3Exception s3e) when (s3e.StatusCode == HttpStatusCode.NotFound)
        {
            // the file does not exist
            _logger.LogWarning("The file {0} does not exist in the bucket {1}", localPath, bucketName);
            return false;
        }
    }

    public async Task<bool> CreateFileAsync(string bucketName, string containerPath, string fileName, Stream fileStream, CancellationToken cancellationToken)
    {
        if (!_isInitalised || _s3Client == null)
        {
            throw new InvalidOperationException("Init has not been ran on this instance");
        }

        var putObjectRequest = new PutObjectRequest
        {
            InputStream = fileStream,
            BucketName = bucketName,
            Key = string.IsNullOrWhiteSpace(containerPath) ? fileName : $"{containerPath}/{fileName}"
        };

        var putResponse = await _s3Client.PutObjectAsync(putObjectRequest, cancellationToken);

        return putResponse.HttpStatusCode == HttpStatusCode.OK;
    }

    public async Task<Stream> GetFileAsync(string bucketName, string fileName, string? containerPath = null)
    {
        if (!_isInitalised || _s3Client == null)
        {
            throw new InvalidOperationException("Init has not been ran on this instance");
        }

        var request = new GetObjectRequest
        {
            BucketName = bucketName,
            Key = string.IsNullOrWhiteSpace(containerPath) ? fileName : $"{containerPath}/{fileName}"
        };

        // Issue request and remember to dispose of the response
        try
        {
            // Don't use 'using' here as it disposes of the memory stream when the function is returned
            var response = await _s3Client.GetObjectAsync(request);
            return response.ResponseStream;
        }
        catch (AmazonS3Exception s3e) when (s3e.StatusCode == HttpStatusCode.NotFound)
        {
            // the file does not exist
            _logger.LogWarning("The file {0} does not exist in the bucket {1}", request.Key, bucketName);
        }

        return null;
    }

    public bool Init(string serviceUrl, string accessKey, string secretKey)
    {
        // there are times access keys etc are used, for instance when connecting to S3 compatible services

        var config = new AmazonS3Config
        {
            ServiceURL = serviceUrl,
            ForcePathStyle = true
        };

        AWSCredentials credentials = new BasicAWSCredentials(
            accessKey,
            secretKey);

        _s3Client = new AmazonS3Client(credentials, config);

        _isInitalised = true;

        return true;
    }

    // this cannot be tested locally, as relies on AWS IAM
    [ExcludeFromCodeCoverage]
    public bool Init(string awsRegion)
    {
        _s3Client = new AmazonS3Client(RegionEndpoint.GetBySystemName(awsRegion));
        _isInitalised = true;
        return true;
    }

    public async Task<bool> CreateContainerAsync(string bucketName, string? parentContainerPath, string containerName)
    {
        if (!_isInitalised || _s3Client == null)
        {
            throw new InvalidOperationException("Init has not been ran on this instance");
        }

        // create an empty file
        using var memoryStream = new MemoryStream(Encoding.UTF8.GetBytes(""));

        // create an empty file with a forward slash at the end, to create the 'folder' 
        return await CreateFileAsync(bucketName, parentContainerPath, $"{containerName}/", memoryStream, new CancellationToken());
    }

    public async Task<bool> CreateBucketAsync(string bucketName)
    {
        if (!_isInitalised || _s3Client == null)
        {
            throw new InvalidOperationException("Init has not been ran on this instance");
        }

        var putBucketRequest = new PutBucketRequest
        {
            BucketName = bucketName,
            UseClientRegion = true
        };

        var putResponse = await _s3Client.PutBucketAsync(putBucketRequest);
        return putResponse.HttpStatusCode == HttpStatusCode.OK;
    }

    /// <summary>
    /// Fetches an array of all child containers and their sub-containers from an S3 bucket.
    /// It uses a recursive method to get all the sub-containers.
    /// </summary>
    /// <param name="bucketName">The name of the S3 bucket.</param>
    /// <param name="parentContainerName">The name of the parent folder to start from or null to start from the bucket root.</param>
    /// <returns>An array of all container names in the bucket.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the S3 client is not initialised.</exception>
    public async Task<string[]> GetChildContainersAsync(string bucketName, string? parentContainerName = null)
    {
        if (!_isInitalised || _s3Client == null)
        {
            throw new InvalidOperationException("Init has not been ran on this instance");
        }

        var allContainers = new List<string>();

        await GetContainersRecursively(bucketName, parentContainerName, allContainers);

        return allContainers.ToArray();
    }

    internal async Task GetContainersRecursively(string bucketName, string? parentContainerName, List<string> allContainers)
    {
        var listParams = new ListObjectsV2Request
        {
            BucketName = bucketName,
            Delimiter = "/"
        };

        if (parentContainerName != null)
        {
            // ensure that the parentContainer ends with a forward slash, to denote a 'container'
            listParams.Prefix = parentContainerName.EndsWith('/') ? parentContainerName : $"{parentContainerName}/";
        }

        var objects = await _s3Client.ListObjectsV2Async(listParams);

        // Add all the current level containers to the allContainers list
        foreach (var prefix in objects.CommonPrefixes)
        {
            allContainers.Add(prefix);

            // Recursively get child containers for the current container
            await GetContainersRecursively(bucketName, prefix, allContainers);
        }
    }
}
