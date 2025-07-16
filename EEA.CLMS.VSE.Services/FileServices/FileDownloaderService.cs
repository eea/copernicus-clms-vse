using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Core.Services.FileServices;
using EEA.CLMS.VSE.Data.Core.Repositories;

namespace EEA.CLMS.VSE.Services.FileServices;

public class FileDownloaderService : IFileDownloaderService
{
    private readonly IVseFileRepository _vseFileRepository;
    private readonly IS3FileManager _s3FileManager;
    private readonly IS3FileConfigurationService _s3FileConfigurationService;

    public FileDownloaderService(IS3FileManager s3FileManager, [FromKeyedServices(S3DatasetLocation.InternalDataBucket)] IS3FileConfigurationService s3FileConfigurationService, IVseFileRepository vseFileRepository)
    {
        _s3FileManager = s3FileManager;
        _s3FileConfigurationService = s3FileConfigurationService;
        _vseFileRepository = vseFileRepository;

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

    public async Task<Stream> GetFileByFileId(int vseFileId)
    {
        var vseFile = await _vseFileRepository.GetById(vseFileId, true);
        return await _s3FileManager.GetFileAsync(_s3FileConfigurationService.BucketName, vseFile.InternalFilename);
    }
}
