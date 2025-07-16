using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Data.Core.Entities;
using Microsoft.AspNetCore.Identity;

namespace EEA.CLMS.VSE.Web.Authentication;

[ExcludeFromCodeCoverage]
public sealed class IdentityUserAccessor(UserManager<AspNetUser> userManager, IdentityRedirectManager redirectManager)
{
    public async Task<AspNetUser> GetRequiredUserAsync(HttpContext context)
    {
        var user = await userManager.GetUserAsync(context.User);

        if (user is null)
        {
            redirectManager.RedirectToWithStatus("Account/InvalidUser",
                $"Error: Unable to load user with ID '{userManager.GetUserId(context.User)}'.", context);
        }

        return user;
    }
}
