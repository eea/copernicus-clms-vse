using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Services.ActivityMessageServices;

public abstract class GenericActivityMessageService: IActivityMessageService
{
    private readonly IUserService _userService;
    protected GenericActivityMessageService(IUserService userService)
    {
        _userService = userService;
    }

    public async Task<string> GetActivityMessageForHomepage(Activity activity)
    {
        var message = await GetBaseMessage(activity);
        message += GetLinkStringForActivityMessage(activity);
        return message;
    }
    public async Task<string> GetActivityMessageForSpecificPage(Activity activity)
    {
        return await GetBaseMessage(activity);
    }

    internal abstract Task<string> GetBaseMessage(Activity activity);

    internal async Task<string> GetCreatorStringForActivityMessage(string userId)
    {
        if (!string.IsNullOrEmpty(userId))
        {
            return $" by {await _userService.GetDisplayNameForUserId(userId)}"; 
        }
        return "";
    }

    internal string GetLinkStringForActivityMessage(Activity activity)
    {
        if (activity.ProductLayerId.HasValue)
        {
            return " for #" + activity.ProductLayerId;
        }
        else if (activity.ValidationDatasetId.HasValue)
        {
            return " for #" + activity.ValidationDatasetId;
        }
        else if (activity.ValidationJobId.HasValue)
        {
            return " for #" + activity.ValidationJobId;
        }

        return "";
    }
}
