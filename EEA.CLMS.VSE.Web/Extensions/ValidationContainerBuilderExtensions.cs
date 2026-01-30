using EEA.CLMS.VSE.Core.Validation.Jobs;
using EEA.CLMS.VSE.Core.Validation;

namespace EEA.CLMS.VSE.Web.Extensions
{
    // Extensions for front-end user input validation
    public static class ValidationContainerBuilderExtensions
    {
        public static void AddFrontEndValidators(this IHostApplicationBuilder builder)
        {
            builder.Services.AddScoped<IJobInputModelValidator, JobInputModelValidator>();
        }
    }
}
