using EEA.CLMS.VSE.Core;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Core.Entities;

[PrimaryKey(nameof(VseFileId))]
public class VSEFile
{
    public int VseFileId { get; set; }
    public string DisplayName { get; set; }
    public string InternalFilename { get; set; }
    public string? UserId { get; set; }
    public DateTime UploadedAt { get; set; }
    public FileType FileType { get; set; }
}
