using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.ServiceData
{
    [ExcludeFromCodeCoverage]
    public class JobStepFileDisplay : FileDisplay
    {
        public JobStepFileDisplay(FileDisplay fileDisplay)
        {
            FileType = fileDisplay.FileType;
            VseFileId = fileDisplay.VseFileId;
            DisplayName = fileDisplay.DisplayName;
        }
        public string? Base64Image { get; set; }
    }
}
