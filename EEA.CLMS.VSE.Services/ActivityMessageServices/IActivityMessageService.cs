using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Services.ActivityMessageServices;

public interface IActivityMessageService
{
    /// <summary>
    /// Gets the activity message, based on specific business logic of the implementer
    /// Homepage activities include additional link text, e.g. " For #10"
    /// </summary>
    /// <returns></returns>
    Task<string> GetActivityMessageForHomepage(Activity activity);
    /// <summary>
    /// Gets the activity message, based on specific business logic of the implementer
    /// </summary>
    /// <returns></returns>
    Task<string> GetActivityMessageForSpecificPage(Activity activity);
}
