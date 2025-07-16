using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Data.Services.Tests.Fixtures;
public class ActivityTestManager
{
    public ActivityTestManager()
    {
    }

    /// <summary>
    /// Used by a number of test methods to consistently create a new activity.
    /// </summary>
    /// <returns>The created activity.</returns>
    public Activity CreateActivityPoco()
    {
        var activity = new Activity
        {
            ActivityType = ActivityType.UploadFile,
            CreatedAt = DateTime.UtcNow
        };

        return activity;
    }
}
