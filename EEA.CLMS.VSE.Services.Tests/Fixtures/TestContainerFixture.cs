using System.Diagnostics.CodeAnalysis;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;

namespace EEA.CLMS.VSE.Services.Tests.Fixtures;

[ExcludeFromCodeCoverage]
public class TestContainerFixture : IDisposable
{
    private readonly IContainer _s3Container;
    private readonly IContainer _rabbitMqContainer;
    private readonly IContainer _smtpContainer;
    private readonly bool _runningInCi = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TF_BUILD"));

    public TestContainerFixture()
    {
        // container network, so localstack can communicate with Postgres
        var network = new NetworkBuilder()
            .WithName(Guid.NewGuid().ToString())
            .Build();

        // init the localstack image we use
        var localstackImage = new ImageFromDockerfileBuilder()
            .WithDockerfileDirectory(CommonDirectoryPath.GetSolutionDirectory(), "EEA.CLMS.VSE.Localstack")
            .WithDockerfile("Dockerfile")
            .WithName("clms-vse-localstack")
            .WithCleanUp(false)
            .Build();

        // init the rabbitMq image we use
        var rabbitMqImage = new ImageFromDockerfileBuilder()
            .WithDockerfileDirectory(CommonDirectoryPath.GetSolutionDirectory(), "EEA.CLMS.VSE.RabbitMQ")
            .WithDockerfile("Dockerfile")
            .WithName("clms-vse-rabbitmq")
            .WithCleanUp(false)
            .Build();

        // init the fake SMTP image we use
        var smtpImage = new ImageFromDockerfileBuilder()
            .WithDockerfileDirectory(CommonDirectoryPath.GetSolutionDirectory(), "EEA.CLMS.VSE.Smtp")
            .WithDockerfile("Dockerfile")
            .WithName("clms-vse-smtp")
            .WithCleanUp(false)
            .Build();

        // create the images
        localstackImage.CreateAsync().Wait();
        rabbitMqImage.CreateAsync().Wait();
        smtpImage.CreateAsync().Wait();

        // init the test containers, which are the project specific PostGIS & Flyway containers 
        _s3Container =
            new ContainerBuilder()
                .WithImage(localstackImage)
                .WithPortBinding(4566, _runningInCi)

                // add it to the network
                .WithNetwork(network)
                .WithNetworkAliases("s3container", "s3.us-east-1.localhost.localstack.cloud")

                // Wait until S3 service is available and buckets have been created
                .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("Ready."))

                // Disable persistence when running unit tests as it is not required
                .WithEnvironment("PERSIST_DEFAULT", "0")

                // Build the container configuration.
                .Build();

        _rabbitMqContainer =
            new ContainerBuilder()
                .WithImage(rabbitMqImage)
                .WithPortBinding(5672, _runningInCi)
                .WithPortBinding(15672, _runningInCi)

                // add it to the network
                .WithNetwork(network)
                .WithNetworkAliases("rabbitmq")

                // Wait until the container is healthy, there are healthchecks in the DockerFile
                .WithWaitStrategy(Wait.ForUnixContainer().UntilContainerIsHealthy())

                // Build the container configuration.
                .Build();

        _smtpContainer =
            new ContainerBuilder()
                .WithImage(smtpImage)
                .WithPortBinding(1025, _runningInCi)
                .WithPortBinding(1080, _runningInCi)

                // add it to the network
                .WithNetwork(network)
                .WithNetworkAliases("smtp")

                // Build the container configuration.
                .Build();

        // start the network
        network.CreateAsync()
            .Wait();

        // start the containers and wait for them to complete
        _s3Container.StartAsync().Wait();
        _rabbitMqContainer.StartAsync().Wait();
        _smtpContainer.StartAsync().Wait();
    }

    public int S3Port => _s3Container.GetMappedPublicPort(4566);
    public int RabbitMQPort => _rabbitMqContainer.GetMappedPublicPort(5672);
    public int SmtpPort => _smtpContainer.GetMappedPublicPort(1025);

    public async void Dispose()
    {
        await _s3Container.DisposeAsync();
    }
}
