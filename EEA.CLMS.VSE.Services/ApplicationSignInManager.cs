using EEA.CLMS.VSE.Data.Core.Entities;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using System.Diagnostics.CodeAnalysis;

[ExcludeFromCodeCoverage]
public class ApplicationSignInManager<TUser> : SignInManager<TUser> where TUser : AspNetUser
{
    private readonly UserManager<TUser> _userManager;

    public ApplicationSignInManager(UserManager<TUser> userManager, IHttpContextAccessor contextAccessor, IUserClaimsPrincipalFactory<TUser> claimsFactory,
        IOptions<IdentityOptions> optionsAccessor, ILogger<SignInManager<TUser>> logger, IAuthenticationSchemeProvider schemes, IUserConfirmation<TUser> confirmation)
        : base(userManager, contextAccessor, claimsFactory, optionsAccessor, logger, schemes, confirmation)
    {
        _userManager = userManager;
    }

    public override async Task<SignInResult> PasswordSignInAsync(string userName, string password, bool rememberMe, bool shouldLockout)
    {
        var user = await UserManager.FindByEmailAsync(userName);

        if (user != null && !user.IsActive)
        {
            return SignInResult.LockedOut;
        }

        return await base.PasswordSignInAsync(userName, password, rememberMe, shouldLockout);
    }

    public override async Task<SignInResult> ExternalLoginSignInAsync(string loginProvider, string providerKey, bool isPersistent, bool bypassTwoFactor)
    {
        var user = await UserManager.FindByLoginAsync(loginProvider, providerKey);

        if (user != null && !user.IsActive)
        {
            return SignInResult.LockedOut;
        }

        return await base.ExternalLoginSignInAsync(loginProvider, providerKey, isPersistent, bypassTwoFactor);
    }

}
