using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Services.ActivityMessageServices;

[ExcludeFromCodeCoverage]
public class JobStepStartedActivityMessageService : GenericActivityMessageService, IActivityMessageService
{
    public JobStepStartedActivityMessageService(IUserService userService) : base(userService) { }
    internal override async Task<string> GetBaseMessage(Activity activity)
    {
        return $"Job step '{activity.ValidationStep.Name}' started{await GetCreatorStringForActivityMessage(activity.UserId)}";
    }
}
