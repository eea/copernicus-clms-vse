using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Services;
using EEA.CLMS.VSE.Web.Authentication;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace EEA.CLMS.VSE.Web.Extensions;

[ExcludeFromCodeCoverage]
public static class AuthenticationContainerBuilderExtension
{
    public static void AddAuthenticationContainer(this IHostApplicationBuilder builder, IConfiguration configuration)
    {
        builder.Services.AddCascadingAuthenticationState();
        builder.Services.AddScoped<IdentityUserAccessor>();
        builder.Services.AddScoped<IdentityRedirectManager>();
        builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

        var authenticationBuilder = builder.Services.AddAuthentication(options =>
        {
            options.DefaultScheme = IdentityConstants.ApplicationScheme;
            options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
        });

        authenticationBuilder.AddIdentityCookies();

        // add multi-tenant Microsoft support, if we have configuration for it 
        if (!string.IsNullOrEmpty(configuration["AUTHENTICATION_MICROSOFT_CLIENTID"]))
        {
            authenticationBuilder.AddMicrosoftAccount(microsoftOptions =>
            {
                microsoftOptions.ClientId = configuration["AUTHENTICATION_MICROSOFT_CLIENTID"] ?? "";
                microsoftOptions.ClientSecret = configuration["AUTHENTICATION_MICROSOFT_CLIENTSECRET"] ?? "";
                microsoftOptions.SignInScheme = IdentityConstants.ExternalScheme;
            });
        }
        if (!string.IsNullOrEmpty(configuration["AUTHENTICATION_OPENID_AUTHORITY"]))
        {
            authenticationBuilder.AddOpenIdConnect(options =>
            {
                options.Authority = configuration["AUTHENTICATION_OPENID_AUTHORITY"];
                options.SignInScheme = IdentityConstants.ExternalScheme;
                options.SignOutScheme = IdentityConstants.ExternalScheme;
                options.ClientId = configuration["AUTHENTICATION_OPENID_CLIENTID"];
                options.ClientSecret = configuration["AUTHENTICATION_OPENID_CLIENTSECRET"];
                options.ResponseType = "code";
#if DEBUG
                options.RequireHttpsMetadata = false;
#endif
                options.SkipUnrecognizedRequests = true;
                options.SaveTokens = true;
                options.Scope.Add("openid");
                options.CallbackPath = "/Account/ExternalLogin";
                options.SignedOutCallbackPath = "/Account/Logout";

                if (Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") != "Development")
                {
                    options.NonceCookie.SecurePolicy = CookieSecurePolicy.Always;
                    options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.Always;
                    options.CorrelationCookie.SameSite = SameSiteMode.Strict;
                }

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    NameClaimType = "preferred_username",
                    RoleClaimType = "roles"
                };
            });
        }

        builder.Services.AddIdentityCore<AspNetUser>(options => options.SignIn.RequireConfirmedAccount = false)
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddSignInManager<ApplicationSignInManager<AspNetUser>>()
            .AddDefaultTokenProviders();

        builder.Services.AddSingleton<IEmailSender<AspNetUser>, IdentityEmailSender>();
    }
}
