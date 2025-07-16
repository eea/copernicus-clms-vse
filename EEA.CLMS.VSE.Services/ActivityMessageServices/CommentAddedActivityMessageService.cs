using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Services.ActivityMessageServices;

[ExcludeFromCodeCoverage]
public class CommentAddedActivityMessageService : GenericActivityMessageService, IActivityMessageService
{
    public CommentAddedActivityMessageService(IUserService userService) : base(userService)
    { }

    internal override async Task<string> GetBaseMessage(Activity activity)
    {
        if (activity.ValidationStep != null)
        {
            return $"Comment added for job step '{activity.ValidationStep.Name}' {await GetCreatorStringForActivityMessage(activity.UserId)}: '{activity.Comment}'";
        }
        if (activity.ValidationDataset != null)
        {
            return $"Comment added against validation dataset {await GetCreatorStringForActivityMessage(activity.UserId)}: '{activity.Comment}'";
        }
        return $"Comment added by {await GetCreatorStringForActivityMessage(activity.UserId)}: '{activity.Comment}'";
    }
}
