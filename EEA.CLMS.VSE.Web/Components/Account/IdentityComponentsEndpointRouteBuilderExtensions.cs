using System.Security.Claims;
using System.Text.Json;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Web.Components.Account.Pages;
using EEA.CLMS.VSE.Web.Components.Account.Pages.Manage;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Primitives;

namespace EEA.CLMS.VSE.Web.Components.Account;

internal static class IdentityComponentsEndpointRouteBuilderExtensions
{
    // These endpoints are required by the Identity Razor components defined in the /Components/Account/Pages directory of this project.
    public static IEndpointConventionBuilder MapAdditionalIdentityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var accountGroup = endpoints.MapGroup("/Account");

        accountGroup.MapPost("/PerformExternalLogin", (
            HttpContext context,
            [FromServices] SignInManager<AspNetUser> signInManager,
            [FromForm] string provider,
            [FromForm] string returnUrl) =>
        {
            IEnumerable<KeyValuePair<string, StringValues>> query =
            [
                new KeyValuePair<string, StringValues>("ReturnUrl", returnUrl),
                new KeyValuePair<string, StringValues>("Action", ExternalLogin.LoginCallbackAction)
            ];

            string redirectUrl = UriHelper.BuildRelative(
                context.Request.PathBase,
                "/Account/ExternalLogin",
                QueryString.Create(query));

            var properties = signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
            return TypedResults.Challenge(properties, [provider]);
        });

        accountGroup.MapPost("/Signout", async (
            HttpContext context,
            ClaimsPrincipal user,
            IConfiguration configuration,
            SignInManager<AspNetUser> signInManager,
            [FromForm] string returnUrl) =>
        {
            await signInManager.SignOutAsync();

            if (user.HasClaim(c => c.Type == ClaimTypes.AuthenticationMethod))
            {
                string authenticationMethod = user.FindFirstValue(ClaimTypes.AuthenticationMethod) ?? "";

                // if they logged in via OpenIdConnect sign them out using the appropriate method
                if (authenticationMethod == OpenIdConnectDefaults.AuthenticationScheme)
                {
                    string logoutUri = $"{configuration["AUTHENTICATION_OPENID_LOGOUT_URL"]}{context.Request.Scheme}://{context.Request.Host}/{returnUrl}&client_id={configuration["AUTHENTICATION_OPENID_CLIENTID"]}";

                    // Sign out from both the local session and the OIDC provider
                    await context.SignOutAsync(OpenIdConnectDefaults.AuthenticationScheme);
                    await signInManager.SignOutAsync();
                    return Results.Redirect(logoutUri);
                }
                if (authenticationMethod == "Microsoft")
                {
                    // Sign out from both the local session and the EntraID provider
                    await context.SignOutAsync("Identity.External");
                    await signInManager.SignOutAsync();
                    return Results.Redirect($"https://login.microsoftonline.com/common/oauth2/v2.0/logout?client_id=client_id={configuration["AUTHENTICATION_MICROSOFT_CLIENTID"]}&post_logout_redirect_uri={context.Request.Scheme}://{context.Request.Host}/{returnUrl}");
                }
            }

            // Clear the existing external cookie to ensure a clean logout process

            return TypedResults.LocalRedirect($"~/{returnUrl}");
        });

        var manageGroup = accountGroup.MapGroup("/Manage").RequireAuthorization();

        manageGroup.MapPost("/LinkExternalLogin", async (
            HttpContext context,
            [FromServices] SignInManager<AspNetUser> signInManager,
            [FromForm] string provider) =>
        {
            // Clear the existing external cookie to ensure a clean login process
            await context.SignOutAsync(IdentityConstants.ExternalScheme);

            string redirectUrl = UriHelper.BuildRelative(
                context.Request.PathBase,
                "/Account/Manage/ExternalLogins",
                QueryString.Create("Action", ExternalLogins.LinkLoginCallbackAction));

            var properties = signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl,
                signInManager.UserManager.GetUserId(context.User));
            return TypedResults.Challenge(properties, [provider]);
        });

        var loggerFactory = endpoints.ServiceProvider.GetRequiredService<ILoggerFactory>();
        var downloadLogger = loggerFactory.CreateLogger("DownloadPersonalData");

        manageGroup.MapPost("/DownloadPersonalData", async (
            HttpContext context,
            [FromServices] UserManager<AspNetUser> userManager,
            [FromServices] AuthenticationStateProvider authenticationStateProvider) =>
        {
            var user = await userManager.GetUserAsync(context.User);
            if (user is null)
            {
                return Results.NotFound($"Unable to load user with ID '{userManager.GetUserId(context.User)}'.");
            }

            string userId = await userManager.GetUserIdAsync(user);
            downloadLogger.LogInformation("User with ID '{UserId}' asked for their personal data.", userId);

            // Only include personal data for download
            var personalData = new Dictionary<string, string>();
            var personalDataProps = typeof(AspNetUser).GetProperties().Where(
                prop => Attribute.IsDefined(prop, typeof(PersonalDataAttribute)));
            foreach (var p in personalDataProps)
            {
                personalData.Add(p.Name, p.GetValue(user)?.ToString() ?? "null");
            }

            var logins = await userManager.GetLoginsAsync(user);
            foreach (var l in logins)
            {
                personalData.Add($"{l.LoginProvider} external login provider key", l.ProviderKey);
            }

            personalData.Add("Authenticator Key", (await userManager.GetAuthenticatorKeyAsync(user))!);
            byte[] fileBytes = JsonSerializer.SerializeToUtf8Bytes(personalData);

            context.Response.Headers.TryAdd("Content-Disposition", "attachment; filename=PersonalData.json");
            return TypedResults.File(fileBytes, "application/json", "PersonalData.json");
        });

        return accountGroup;
    }
}
