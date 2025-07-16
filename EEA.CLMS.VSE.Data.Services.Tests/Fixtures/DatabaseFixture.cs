using System.Diagnostics.CodeAnalysis;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Configurations;
using Microsoft.EntityFrameworkCore;
using IContainer = DotNet.Testcontainers.Containers.IContainer;

namespace EEA.CLMS.VSE.Data.Services.Tests.Fixtures;

/// <summary>
/// Contains the logic to stand up and dispose shared resources across test collections
/// </summary>
[ExcludeFromCodeCoverage]
public class DatabaseFixture : IDisposable
{
    private const string DatabaseName = "clmsvse";

    // the port we'll use for Postgres. Defining this port allows us to conveniently examine database tables during
    // local testing using a consistent connection strong
    private const int PostgresPort = 8724;
    private static readonly string DatabasePassword = "jba";
    private readonly IContainer _postGisContainer;

    private readonly bool _runningInCi = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TF_BUILD"));

    public DatabaseFixture()
    {
        // container network, so flyway can communicate with Postgres
        var network = new NetworkBuilder()
            .WithName(Guid.NewGuid().ToString())
            .Build();

        // init the Postgres image we use
        var postGisImage = new ImageFromDockerfileBuilder()
            .WithDockerfileDirectory(CommonDirectoryPath.GetSolutionDirectory(), "EEA.CLMS.VSE.Database/Docker")
            .WithDockerfile("Dockerfile")
            .WithName("clms-vse-postgres")
            .WithCleanUp(false)
            .Build();

        // create the image
        postGisImage.CreateAsync().Wait();

        // init the test containers, which are the project specific PostGIS & Flyway containers 
        _postGisContainer =
            new ContainerBuilder()
                .WithImage(postGisImage)

                // configure envvars
                .WithEnvironment("PGPORT", PostgresPort.ToString())
                .WithEnvironment("POSTGRES_USER", "jba")
                .WithEnvironment("POSTGRES_PASSWORD", DatabasePassword)
                .WithEnvironment("POSTGRES_DB", DatabaseName)
                .WithEnvironment("PROJECT_NAME", DatabaseName)
                .WithEnvironment("POSTGRES_INITDB_ARGS", "--encoding=UTF-8")

                // Bind the Postgres of the container to a random port on the host if in CI, otherwise use PostgresPort (so we can examine locally in pgAdmin consistently)
                .WithPortBinding(PostgresPort, _runningInCi)

                // Wait until the container is healthy, there are healthchecks in the DockerFile
                .WithWaitStrategy(Wait.ForUnixContainer().UntilContainerIsHealthy())

                // add it to the network
                .WithNetwork(network)
                .WithNetworkAliases("postgres")

                // Build the container configuration.
                .Build();

        string flywayBindMount = $"{CommonDirectoryPath.GetSolutionDirectory(Directory.GetCurrentDirectory()).DirectoryPath}/EEA.CLMS.VSE.Database/migrations";

        var flywayContainer = new ContainerBuilder()
            .WithImage("flyway/flyway:10.8.1")

            // run the migration on start
            .WithEntrypoint(
                "flyway",
                "migrate",
                $"-url=jdbc:postgresql://postgres:{PostgresPort}/{DatabaseName}",
                "-schemas=public",
                $"-user={DatabaseName}",
                $"-password={DatabasePassword}",
                $"-placeholders.projectname={DatabaseName}")

            // mount the migration scripts
            .WithBindMount(flywayBindMount, "/flyway/sql", AccessMode.ReadOnly)

            // Wait until the flyway command completes as expected
            .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("Successfully applied \\d+.*"))

            // add it to the network
            .WithNetwork(network)

            // Build the container configuration.
            .Build();

        // start the network
        network.CreateAsync()
            .Wait();

        // start the postgis container and wait for it to complete
        _postGisContainer.StartAsync().Wait();

        // start the flyway container and wait for it to complete the migration, wait a maximum of 30 seconds for the scripts to run
        bool flywayMigrationSuccessful = flywayContainer.StartAsync().Wait(TimeSpan.FromSeconds(30));

        if (!flywayMigrationSuccessful)
        {
            // get the logs of the container
            var logs = flywayContainer.GetLogsAsync().Result;

            throw new Exception(
                $@"Flyway migration did not finish in under 30 seconds. 
                        It's likely there is an error in the script. Review the error logs of the flyway container below:
                        {logs.Stderr}");
        }
    }

    public ApplicationDbContext ApplicationDbContext =>
        new(
            new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseNpgsql(
                    DatabaseContextOptionsBuilder.GetDbContextOptions(ConnectionString)
                ).Options
        );

    public string ConnectionString => $"Server={Hostname};Port={Port};Database={DatabaseName};User Id=jba;Password={DatabasePassword};Timeout=300;CommandTimeout=300";
    public string Hostname => _postGisContainer.Hostname;
    public int Port => _postGisContainer.GetMappedPublicPort(PostgresPort);


    public void Dispose()
    {
        _postGisContainer.DisposeAsync();
    }
}
