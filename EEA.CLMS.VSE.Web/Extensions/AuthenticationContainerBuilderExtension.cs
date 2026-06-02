using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core.Validation;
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

        builder.Services.AddIdentityCore<AspNetUser>(options =>
        {
            options.SignIn.RequireConfirmedAccount = false;
            options.Password.RequireDigit = PasswordPolicyAttribute.DefaultRequireDigit;
            options.Password.RequireLowercase = PasswordPolicyAttribute.DefaultRequireLowercase;
            options.Password.RequireNonAlphanumeric = PasswordPolicyAttribute.DefaultRequireNonAlphanumeric;
            options.Password.RequireUppercase = PasswordPolicyAttribute.DefaultRequireUppercase;
            options.Password.RequiredLength = PasswordPolicyAttribute.DefaultRequiredLength;
            options.Password.RequiredUniqueChars = PasswordPolicyAttribute.DefaultRequiredUniqueChars;
        })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddSignInManager<ApplicationSignInManager<AspNetUser>>()
            .AddDefaultTokenProviders();

        builder.Services.AddSingleton<IEmailSender<AspNetUser>, IdentityEmailSender>();
    }
}
