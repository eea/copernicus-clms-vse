using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Services.ActivityMessageServices;

[ExcludeFromCodeCoverage]
public class ObjectCreatedActivityMessageService : GenericActivityMessageService, IActivityMessageService
{
    public ObjectCreatedActivityMessageService(IUserService userService) : base(userService) { }
    internal override async Task<string> GetBaseMessage(Activity activity)
    {
        //The worker process will populate the commnent with the number of files created,
        //Format will be "X Files created (for #123)"
        return activity.Comment + await GetCreatorStringForActivityMessage(activity.UserId);
    }
}
