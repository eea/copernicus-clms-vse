using EEA.CLMS.VSE.Core.ServiceData;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;

namespace EEA.CLMS.VSE.Services.FileServices;

public class FileService : IFileService
{
    private readonly IVseFileRepository _vseFileRepository;

    public FileService(IVseFileRepository vseFileRepository)
    {
        _vseFileRepository = vseFileRepository;
    }
    public async Task<FileDisplay> GetFileDisplayForFileId(int vseFileId)
    {
        var vseFile = await _vseFileRepository.GetById(vseFileId, true);
        return GetFileDisplayForFile(vseFile);
    }


    public FileDisplay GetFileDisplayForFile(VSEFile file)
    {
        //TODO this probably belongs somewhere else. For now validationDatasetService is the only place which uses FileDisplay
        var fileDisplay = new FileDisplay();
        fileDisplay.VseFileId = file.VseFileId;
        fileDisplay.FileType = file.FileType;
        fileDisplay.DisplayName = file.DisplayName;
        return fileDisplay;
    }
}
