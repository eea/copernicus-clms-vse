using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Services.ActivityMessageServices;

[ExcludeFromCodeCoverage]
public class JobFailedActivityMessageService : GenericActivityMessageService, IActivityMessageService
{
    public JobFailedActivityMessageService(IUserService userService) : base(userService) { }
    internal override async Task<string> GetBaseMessage(Activity activity)
    {
        return $"Job failed{await GetCreatorStringForActivityMessage(activity.UserId)}";
    }
}
