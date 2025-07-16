namespace EEA.CLMS.VSE.Services.FileServices;

public interface IS3FileManager
{
    /// <summary>
    /// Retrieves a file from storage for a given container.
    /// </summary>
    /// <param name="bucketName"></param>
    /// <param name="fileName"></param>
    /// <param name="containerPath"></param>
    /// <returns></returns>
    Task<Stream> GetFileAsync(string bucketName, string fileName, string? containerPath = null);

    /// <summary>
    /// Adds a given stream to the supplied container
    /// </summary>
    /// <param name="bucketName"></param>
    /// <param name="containerPath"></param>
    /// <param name="fileName"></param>
    /// <param name="fileStream"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    Task<bool> CreateFileAsync(string bucketName, string containerPath, string fileName, Stream fileStream, CancellationToken cancellationToken);

    /// <summary>
    /// Generic initialise method to create a filemanager for external S3
    /// </summary>
    /// <returns></returns>
    bool Init(string serviceUrl, string accessKey, string secretKey);

    /// <summary>
    /// Generic initialise method to create a filemanager when using AWS IAM
    /// </summary>
    /// <returns></returns>
    bool Init(string awsRegion);

    /// <summary>
    /// Gets a list of all containers that reside in a given parent container.
    /// It does not iterate grandchildren
    /// </summary>
    Task<string[]> GetChildContainersAsync(string bucketName, string? parentContainerName);

    /// <summary>
    /// Creates a container within a given S3 bucket
    /// </summary>
    /// <param name="bucketName"></param>
    /// <param name="parentContainerPath"></param>
    /// <param name="containerName"></param>
    /// <returns></returns>
    Task<bool> CreateContainerAsync(string bucketName, string? parentContainerPath, string containerName);

    /// <summary>
    /// Creates an S3 bucket
    /// </summary>
    /// <param name="bucketName"></param>
    /// <returns></returns>
    Task<bool> CreateBucketAsync(string bucketName);
}
