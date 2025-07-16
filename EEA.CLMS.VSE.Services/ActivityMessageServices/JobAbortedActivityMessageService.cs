using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Services.ActivityMessageServices;

[ExcludeFromCodeCoverage]
public class JobAbortedActivityMessageService : GenericActivityMessageService, IActivityMessageService
{
    public JobAbortedActivityMessageService(IUserService userService) : base(userService) { }
    internal override async Task<string> GetBaseMessage(Activity activity)
    {
        return $"Job aborted{await GetCreatorStringForActivityMessage(activity.UserId)}";
    }
}
