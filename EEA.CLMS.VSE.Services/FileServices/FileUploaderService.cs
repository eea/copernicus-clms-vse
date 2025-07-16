using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Core.Services.FileServices;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using Microsoft.AspNetCore.Components.Forms;

namespace EEA.CLMS.VSE.Services.FileServices;

public class FileUploaderService : IFileUploaderService
{
    private readonly IVseFileRepository _vseFileRepository;
    private readonly IS3FileManager _s3FileManager;
    private readonly IS3FileConfigurationService _s3FileConfigurationService;
    private readonly IUserService _userService;
    private readonly IServiceProvider _serviceProvider;

    public FileUploaderService(IS3FileManager s3FileManager, [FromKeyedServices(S3DatasetLocation.InternalDataBucket)] IS3FileConfigurationService s3FileConfigurationService, IVseFileRepository vseFileRepository, IUserService userService, IServiceProvider serviceProvider)
    {
        _s3FileManager = s3FileManager;
        _s3FileConfigurationService = s3FileConfigurationService;
        _vseFileRepository = vseFileRepository;
        _userService = userService;
        _serviceProvider = serviceProvider;

        if (string.IsNullOrEmpty(_s3FileConfigurationService.ServiceUrl))
        {
            _s3FileManager.Init(_s3FileConfigurationService.AwsRegion);
        }
        else
        {
            _s3FileManager.Init(
                _s3FileConfigurationService.ServiceUrl,
                _s3FileConfigurationService.AccessKey,
                _s3FileConfigurationService.SecretKey);
        }
    }

    // IServiceProvider cannot be reliably mocked, and each of the implementations has relevant testing applied to it
    [ExcludeFromCodeCoverage]
    public Task<bool> ValidateFile(IBrowserFile file, FileType fileType, long maxFileSizeInMb, string[] allowedFileTypes)
    {
        // do the validation (keyed per fileType)
        var validator = _serviceProvider.GetRequiredKeyedService<IFileVerificationService>(fileType);

        return validator.IsFileValid(file, maxFileSizeInMb, allowedFileTypes);
    }

    public async Task<int> UploadFileToStorage(IBrowserFile file, FileType fileType, CancellationToken cancellationToken)
    {
        string internalFileName = Guid.NewGuid().ToString();

        var currentUserInfo = await _userService.GetCurrentUserInfo();

        // upload the file to S3
        await _s3FileManager.CreateFileAsync(
            _s3FileConfigurationService.BucketName,
            "",
            internalFileName,
            file.OpenReadStream(file.Size, cancellationToken),
            cancellationToken);

        // add the file to the database
        var fileDatabaseObject = await _vseFileRepository.Create(new VSEFile
        {
            DisplayName = file.Name,
            FileType = fileType,
            InternalFilename = internalFileName,
            UploadedAt = DateTime.UtcNow,
            UserId = currentUserInfo.Id
        });

        return fileDatabaseObject.VseFileId;
    }
}
