using EEA.CLMS.VSE.Core.Models;
using System.ComponentModel.DataAnnotations;

namespace EEA.CLMS.VSE.Core.Validation
{
    public interface IJobInputModelValidator
    {
        IReadOnlyList<ValidationResult> Validate(JobInputModel model);
    }
}
