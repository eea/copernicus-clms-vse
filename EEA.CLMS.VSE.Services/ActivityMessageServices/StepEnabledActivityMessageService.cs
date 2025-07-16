using EEA.CLMS.VSE.Core.Extensions;
using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Services.ActivityMessageServices;

[ExcludeFromCodeCoverage]
public class StepEnabledActivityMessageService : GenericActivityMessageService, IActivityMessageService
{
    public StepEnabledActivityMessageService(IUserService userService) : base(userService) { }
    internal override async Task<string> GetBaseMessage(Activity activity)
    {
        return $"{activity.ProductLayerValidationStepConfiguration.StepType.GetDescription()} validation step '{activity.ProductLayerValidationStepConfiguration.ValidationStep}' enabled{await GetCreatorStringForActivityMessage(activity.UserId)}";
    }
}
