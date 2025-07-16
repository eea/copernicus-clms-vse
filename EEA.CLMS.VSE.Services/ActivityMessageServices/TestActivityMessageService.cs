using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Services.ActivityMessageServices;

/// <summary>
/// Only to be used for unit testing. Abstract class testing for GenericActivityMessageService is awkward
/// Concrete implementation is far easier to test
/// </summary>
public class TestActivityMessageService : GenericActivityMessageService, IActivityMessageService
{
    public TestActivityMessageService(IUserService userService) : base(userService) { }
    internal override Task<string> GetBaseMessage(Activity activity)
    {
        return Task.FromResult("Test");
    }
}