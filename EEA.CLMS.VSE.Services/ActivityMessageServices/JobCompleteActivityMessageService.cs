using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Services.ActivityMessageServices;

[ExcludeFromCodeCoverage]
public class JobCompleteActivityMessageService : GenericActivityMessageService, IActivityMessageService
{
    public JobCompleteActivityMessageService(IUserService userService) : base(userService) { }
    internal override async Task<string> GetBaseMessage(Activity activity)
    {
        return $"Job completed{await GetCreatorStringForActivityMessage(activity.UserId)}";
    }
}