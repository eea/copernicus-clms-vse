using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.ServiceData
{
    [ExcludeFromCodeCoverage]
    public class FileDisplay
    {
        public int VseFileId { get; set; }
        public FileType FileType { get; set; }
        public string DisplayName { get; set; }
    }
}
