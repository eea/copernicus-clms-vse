using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Services.Extensions;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Services;

public class ApplicationDbContext : IdentityDbContext<AspNetUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    { }

    public DbSet<VSEFile> VseFile { get; set; }
    public DbSet<Boundary> Boundaries { get; set; }
    public DbSet<ProductLayer> ProductLayers { get; set; }
    public DbSet<Activity> Activities { get; set; }
    public DbSet<ValidationDataset> ValidationDatasets { get; set; }
    public DbSet<ValidationDatasetVersion> ValidationDatasetVersions { get; set; }
    public DbSet<ValidationJob> ValidationJobs { get; set; }
    public DbSet<ValidationJobFile> ValidationJobFiles { get; set; }
    public DbSet<ValidationStep> ValidationSteps { get; set; }
    public DbSet<ValidationStepFile> ValidationStepFiles { get; set; }
    public DbSet<ValidationModule> ValidationModules { get; set; }
    public DbSet<ValidationJobDisplay> ValidationJobDisplays { get; set; }
    public DbSet<ProductLayerValidationStepConfiguration> ProductLayerValidationStepConfigurations { get; set; }
    public DbSet<ReportStyle> ReportStyles { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseNpgsql(o => o.UseNetTopologySuite());
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasPostgresExtension("postgis");
        builder.ToSnakeCaseNames();

        builder.Entity<ValidationJob>()
            .Property(x => x.AggregatedCategories)
            .HasColumnType("jsonb");

        // Explicitly map entities to their corresponding table
        builder.Entity<Boundary>().ToTable("boundary");
        builder.Entity<ProductLayer>().ToTable("product_layer");
        builder.Entity<Activity>().ToTable("activity");
        builder.Entity<ValidationDataset>().ToTable("validation_dataset");
        builder.Entity<ValidationJob>().ToTable("validation_job");
        builder.Entity<ValidationJobFile>().ToTable("validation_job_file");
        builder.Entity<ValidationStep>().ToTable("validation_step");
        builder.Entity<ValidationStepFile>().ToTable("validation_step_file");
        builder.Entity<ValidationDatasetVersion>().ToTable("validation_dataset_version");
        builder.Entity<ValidationModule>().ToTable("validation_module");
        builder.Entity<ProductLayerValidationStepConfiguration>().ToTable("product_layer_validation_step_configuration");
        builder.Entity<ReportStyle>().ToTable("report_style");

        // add views
        builder.Entity<ValidationJobDisplay>().ToView("v_validation_job_display");
    }
}
