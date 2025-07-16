using EEA.CLMS.VSE.Core;

namespace EEA.CLMS.VSE.Services.ActivityMessageServices
{
    public interface IActivityMessageServiceResolver
    {
        IActivityMessageService GetActivityMessageServiceProvider(ActivityType activityType);
    }
}
