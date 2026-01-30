using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Services.Extensions;
using EEA.CLMS.VSE.Services;
using EEA.CLMS.VSE.Services.FileServices;
using EEA.CLMS.VSE.Services.MailerServices;
using EEA.CLMS.VSE.Services.Messaging;
using EEA.CLMS.VSE.Web.Components;
using EEA.CLMS.VSE.Web.Components.Account;
using EEA.CLMS.VSE.Web.Extensions;
using EEA.CLMS.VSE.Web.Services;
using Microsoft.AspNetCore.HttpOverrides;

[ExcludeFromCodeCoverage]
internal class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Add services to the container.
        builder.Services.AddRazorComponents()
            .AddInteractiveServerComponents();

        builder.AddEntityFrameworkServices(builder.Configuration);

        // add healthcheck implementation
        builder.Services.AddHealthChecks()
            .AddCheck<HealthCheckService>("WebServiceHealth");

        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.RequireHeaderSymmetry = false;
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownNetworks.Clear();
            options.KnownProxies.Clear();
        });

        // add authentication
        builder.AddAuthenticationContainer(builder.Configuration);

        // add our services/business logic

        builder.AddSharedServices();

        // add front-end validators
        builder.AddFrontEndValidators();

        builder.AddFileServices(new S3FileConfigurationService(
                builder.Configuration["AWS_REGION"],
                builder.Configuration["INTERNAL_DATA_S3_SERVICEURL"],
                builder.Configuration["INTERNAL_DATA_S3_ACCESSKEY"],
                builder.Configuration["INTERNAL_DATA_S3_SECRETKEY"],
                builder.Configuration["INTERNAL_DATA_S3_BUCKET"]),
            new S3FileConfigurationService(
                builder.Configuration["AWS_REGION"],
                builder.Configuration["INTERNAL_PRODUCT_LAYER_S3_SERVICEURL"],
                builder.Configuration["INTERNAL_PRODUCT_LAYER_S3_ACCESSKEY"],
                builder.Configuration["INTERNAL_PRODUCT_LAYER_S3_SECRETKEY"],
                builder.Configuration["INTERNAL_PRODUCT_LAYER_S3_BUCKET"]));

        builder.AddMailerServices(new MailerConfigurationService(
            Convert.ToInt32(builder.Configuration["MAILER_PORT"]),
            builder.Configuration["MAILER_HOST"],
            builder.Configuration["MAILER_FROM"],
            builder.Configuration["MAILER_USER"],
            builder.Configuration["MAILER_PASS"]));

        builder.Services.AddSingleton<IApplicationConfigurationService,
            ApplicationConfigurationService>(x => new ApplicationConfigurationService(builder.Configuration["ROOT_URI"]));

        if (Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") != "Development")
        {
            builder.Services.AddAntiforgery(options => { options.Cookie.SecurePolicy = CookieSecurePolicy.Always; });
        }

        builder.AddQueueing(new QueueingConfigurationSettings
            {
                RabbitMqConsumerConcurrency = 5,
                ConnectionString = new Uri(builder.Configuration["BROKER_CONNECTION_STRING"])
            }
        );

        var app = builder.Build();

        // expost healthchecks
        app.MapHealthChecks("/health");

        // ensure we capture global exceptions
        app.UseExceptionHandler();

        // ensure we set the appropriate security headers
        app.Use(async (context, next) =>
        {
            context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
            context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
            context.Response.Headers.Append("Referrer-Policy", "strict-origin");
            context.Response.Headers.Append("Content-Security-Policy", "frame-ancestors 'self'; form-action 'self' https://login.microsoftonline.com; default-src 'self'; font-src 'self' ;img-src 'self' data:; script-src 'self'; style-src 'self';");
            context.Response.Headers.Append("X-Frame-Options", "SAMEORIGIN");
            context.Response.Headers.Append("Permissions-Policy", "accelerometer=(), camera=(), geolocation=(), gyroscope=(), magnetometer=(), microphone=(), payment=(), usb=()");

            await next();
        });


        // Configure the HTTP request pipeline.
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Error", true);

            // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
            app.UseHsts();
        }
        else
        {
            app.UseHttpsRedirection();
            app.UseDeveloperExceptionPage();
        }


        app.UseStaticFiles();
        app.UseAntiforgery();
        app.UseForwardedHeaders(new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedProto
        });

        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode();

        // add the identity paths
        app.MapIdentityApi<AspNetUser>();

        // Add additional endpoints required by the Identity /Account Razor components.
        app.MapAdditionalIdentityEndpoints();

        app.Run();
    }
}
