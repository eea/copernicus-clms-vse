using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Data.Core.Repositories;
using EEA.CLMS.VSE.Data.Services.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EEA.CLMS.VSE.Data.Services.Extensions;

[ExcludeFromCodeCoverage]
public static class DataLayerContainerBuilderExtension
{
    public static void AddEntityFrameworkServices(this IHostApplicationBuilder builder, IConfiguration configuration)
    {
        // Retrieve connection string from app settings
        string? connectionString = configuration["CONNECTION_STRING"];

        if (string.IsNullOrEmpty(connectionString))
        {
            throw new ArgumentException("Connection string cannot be null");
        }

        builder
            .Services

            //.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(connectionString))
            .AddDbContext<ApplicationDbContext>(options =>
                options.UseNpgsql(DatabaseContextOptionsBuilder.GetDbContextOptions(connectionString))
            );

        builder.Services.AddScoped<IAspNetUserRepository, AspNetUserRepository>();
        builder.Services.AddScoped<IBoundaryRepository, BoundaryRepository>();
        builder.Services.AddScoped<IProductLayerRepository, ProductLayerRepository>();
        builder.Services.AddScoped<IVseFileRepository, VseFileRepository>();
        builder.Services.AddScoped<IProductLayerValidationStepRepository, ProductLayerValidationStepRepository>();
        builder.Services.AddScoped<IActivityRepository, ActivityRepository>();
        builder.Services.AddScoped<IValidationDatasetRepository, ValidationDatasetRepository>();
        builder.Services.AddScoped<IValidationJobRepository, ValidationJobRepository>();
        builder.Services.AddScoped<IValidationStepRepository, ValidationStepRepository>();
        builder.Services.AddScoped<IValidationModuleRepository, ValidationModuleRepository>();
        builder.Services.AddScoped<IReportStyleRepository, ReportStyleRepository>();
    }
}
