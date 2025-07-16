using EEA.CLMS.VSE.Core.Extensions;
using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Services.ActivityMessageServices;

[ExcludeFromCodeCoverage]
public class ValidationDatasetCreatedActivityMessageService : GenericActivityMessageService, IActivityMessageService
{
    public ValidationDatasetCreatedActivityMessageService(IUserService userService) : base(userService) { } 
    internal override async Task<string> GetBaseMessage(Activity activity)
    {
        return $"Validation dataset created{await GetCreatorStringForActivityMessage(activity.UserId)}";
    }
}
