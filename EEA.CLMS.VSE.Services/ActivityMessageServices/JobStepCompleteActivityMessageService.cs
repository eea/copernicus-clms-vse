using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Services.ActivityMessageServices;

[ExcludeFromCodeCoverage]
public class JobStepCompleteActivityMessageService : GenericActivityMessageService, IActivityMessageService
{
    public JobStepCompleteActivityMessageService(IUserService userService) : base(userService) { }
    internal override async Task<string> GetBaseMessage(Activity activity)
    {
        return $"Job step '{activity.ValidationStep.Name}' marked complete{await GetCreatorStringForActivityMessage(activity.UserId)}";
    }
}
