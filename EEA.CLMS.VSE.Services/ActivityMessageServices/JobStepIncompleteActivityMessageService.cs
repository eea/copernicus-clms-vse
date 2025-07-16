using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Services.ActivityMessageServices;

[ExcludeFromCodeCoverage]
public class JobStepIncompleteActivityMessageService : GenericActivityMessageService, IActivityMessageService
{
    public JobStepIncompleteActivityMessageService(IUserService userService) : base(userService) { }
    internal override async Task<string> GetBaseMessage(Activity activity)
    {
        return $"Job step '{activity.ValidationStep.Name}' marked incomplete{await GetCreatorStringForActivityMessage(activity.UserId)}";
    }
}
