using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Core.Services.FileServices;
using EEA.CLMS.VSE.Core.Services.MailerServices;
using EEA.CLMS.VSE.Services;
using EEA.CLMS.VSE.Services.ActivityMessageServices;
using EEA.CLMS.VSE.Services.FileServices;
using EEA.CLMS.VSE.Services.MailerServices;
using EEA.CLMS.VSE.Services.Services;
using EEA.CLMS.VSE.Web.Services;

namespace EEA.CLMS.VSE.Web.Extensions;

[ExcludeFromCodeCoverage]
public static class ServiceContainerBuilderExtensions
{
    public static void AddSharedServices(this IHostApplicationBuilder builder)
    {
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
        builder.Services.AddProblemDetails();
        builder.Services.AddScoped<IUserService, UserService>();
        builder.Services.AddScoped<IBoundaryDatasetService, BoundaryDatasetService>();
        builder.Services.AddScoped<IValidationDatasetService, ValidationDatasetService>();

        builder.Services.AddScoped<IProductLayerService, ProductLayerService>();
        builder.Services.AddSingleton<ProductLayerConfigurationParameters>(_ => new ProductLayerConfigurationParameters($"{Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)}/ProductLayerStepConfiguration.json"));
        builder.Services.AddScoped<IProductLayerStepConfigurationService, ProductLayerStepConfigurationService>();
        builder.Services.AddScoped<IValidationJobService, ValidationJobService>();
        builder.Services.AddScoped<IReportStyleService, ReportStyleService>();

        builder.AddActivityMessageServices();
    }

    public static void AddFileServices(this IHostApplicationBuilder builder, S3FileConfigurationService internalDataS3FileConfiguration, S3FileConfigurationService internallyHostedProductLayerS3FileConfiguration)
    {
        builder.Services.AddScoped<IS3FileManager, S3FileManager>();
        builder.Services.AddScoped<IFileUploaderService, FileUploaderService>();
        builder.Services.AddScoped<IFileDownloaderService, FileDownloaderService>();
        builder.Services.AddScoped<IFileService, FileService>();
        builder.Services.AddKeyedScoped<IFileVerificationService, BoundaryFileVerificationService>(FileType.Boundary);
        builder.Services.AddKeyedScoped<IFileVerificationService, QcToolOutputFileVerificationService>(FileType.QCToolOutput);
        builder.Services.AddKeyedScoped<IFileVerificationService, ReportFileVerificationService>(FileType.UsabilityReport);
        builder.Services.AddKeyedScoped<IFileVerificationService, ReportFileVerificationService>(FileType.ValidationReport);
        builder.Services.AddKeyedScoped<IFileVerificationService, ValidationDatasetFileVerificationService>(FileType.BlindValidation);
        builder.Services.AddKeyedScoped<IFileVerificationService, ValidationDatasetFileVerificationService>(FileType.PlausibilityValidation);
        builder.Services.AddKeyedScoped<IFileVerificationService, SupportingDocumentationFileVerificationService>(FileType.SupportingDocumentation);
        builder.Services.AddKeyedScoped<IFileVerificationService, ReportStyleFileVerificationService>(FileType.ReportStyleDocument);
        builder.Services.AddScoped<IGeoPackageFileVerificationService, GeoPackageFileVerificationService>();
        builder.Services.AddScoped<IJsonFileVerificationService, JsonFileVerificationService>();

        builder
            .Services
            .AddKeyedSingleton<IS3FileConfigurationService>(S3DatasetLocation.InternalDataBucket,
                internalDataS3FileConfiguration);

        builder
            .Services
            .AddKeyedSingleton<IS3FileConfigurationService>(S3DatasetLocation.InternalProductLayerBucket,
                internallyHostedProductLayerS3FileConfiguration);
    }

    public static void AddActivityMessageServices(this IHostApplicationBuilder builder)
    {
        builder.Services.AddScoped<IActivityService, ActivityService>();
        builder.Services.AddScoped<IActivityMessageServiceResolver, ActivityMessageServiceResolver>();
        builder.Services.AddKeyedScoped<IActivityMessageService, CommentAddedActivityMessageService>(ActivityType.CommentAdded);
        builder.Services.AddKeyedScoped<IActivityMessageService, JobCompleteActivityMessageService>(ActivityType.JobComplete);
        builder.Services.AddKeyedScoped<IActivityMessageService, JobCreatedActivityMessageService>(ActivityType.JobCreated);
        builder.Services.AddKeyedScoped<IActivityMessageService, JobFailedActivityMessageService>(ActivityType.JobFailed);
        builder.Services.AddKeyedScoped<IActivityMessageService, JobAbortedActivityMessageService>(ActivityType.JobAborted);
        builder.Services.AddKeyedScoped<IActivityMessageService, JobStartedActivityMessageService>(ActivityType.JobStarted);
        builder.Services.AddKeyedScoped<IActivityMessageService, JobStepCompleteActivityMessageService>(ActivityType.JobStepComplete);
        builder.Services.AddKeyedScoped<IActivityMessageService, JobStepFailedActivityMessageService>(ActivityType.JobStepFailed);
        builder.Services.AddKeyedScoped<IActivityMessageService, JobStepIncompleteActivityMessageService>(ActivityType.JobStepIncomplete);
        builder.Services.AddKeyedScoped<IActivityMessageService, JobStepSkippedActivityMessageService>(ActivityType.JobStepSkipped);
        builder.Services.AddKeyedScoped<IActivityMessageService, JobStepStartedActivityMessageService>(ActivityType.JobStepStarted);
        builder.Services.AddKeyedScoped<IActivityMessageService, ObjectCreatedActivityMessageService>(ActivityType.ObjectCreated);
        builder.Services.AddKeyedScoped<IActivityMessageService, StepDisabledActivityMessageService>(ActivityType.StepDisabled);
        builder.Services.AddKeyedScoped<IActivityMessageService, StepEnabledActivityMessageService>(ActivityType.StepEnabled);
        builder.Services.AddKeyedScoped<IActivityMessageService, UploadFileActivityMessageService>(ActivityType.UploadFile);
        builder.Services.AddKeyedScoped<IActivityMessageService, ValidationDatasetCreatedActivityMessageService>(ActivityType.ValidationDatasetCreated);
    }

    public static void AddMailerServices(this IHostApplicationBuilder builder, MailerConfigurationService mailerConfigurationService)
    {
        builder.Services.AddSingleton<IMailerService, MailerService>();
        builder.Services.AddSingleton<ISmtpClient, SmtpClientWrapper>();
        builder.Services.AddSingleton<IMailerConfigurationService, MailerConfigurationService>(x => mailerConfigurationService);
        builder.Services.AddScoped<IVseMailerService, VseMailerService>();
    }
}
