using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core;

namespace EEA.CLMS.VSE.Services.ActivityMessageServices
{
    [ExcludeFromCodeCoverage]
    public class ActivityMessageServiceResolver: IActivityMessageServiceResolver
    {
        private readonly IServiceProvider _serviceProvider;
        public ActivityMessageServiceResolver(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public IActivityMessageService GetActivityMessageServiceProvider(ActivityType activityType)
        {
            return _serviceProvider.GetRequiredKeyedService<IActivityMessageService>(activityType);
        }
    }
}
