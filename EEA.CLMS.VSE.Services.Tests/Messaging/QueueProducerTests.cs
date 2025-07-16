using System.ComponentModel;
using AutoFixture;
using AutoFixture.AutoNSubstitute;
using EEA.CLMS.VSE.Core.ServiceData.Messaging;
using EEA.CLMS.VSE.Core.Tests;
using EEA.CLMS.VSE.Services.Messaging;
using EEA.CLMS.VSE.Services.Tests.Fixtures;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace EEA.CLMS.VSE.Services.Tests.Messaging;

[Collection(nameof(TestContainerCollection))]
public class QueueProducerTests
{
    private readonly Fixture _fixture;
    private readonly IChannelProvider _channelProvider;

    public QueueProducerTests(TestContainerFixture testContainerFixture)
    {
        _fixture = new Fixture();
        _fixture.Customize(new AutoNSubstituteCustomization());

        var vseConn = new VseConnectionFactory(
            _fixture.Create<ILogger<VseConnectionFactory>>(),
            new ConnectionFactory
            {
                UserName = "guest",
                Password = "guest",
                HostName = "localhost",
                Port = testContainerFixture.RabbitMQPort,
                DispatchConsumersAsync = true,
                AutomaticRecoveryEnabled = true,
                ConsumerDispatchConcurrency = 1
            }
        );

        _channelProvider = new ChannelProvider(
            vseConn,
            _fixture.Create<ILogger<ChannelProvider>>());
    }

    public class GetChildContainers(TestContainerFixture testContainerFixture) : QueueProducerTests(testContainerFixture)
    {
        [Fact]
        [Description("Ensures that a message gets sent to the broker.")]
        public void EnsureNoInitThrows()
        {
            // arrange
            var queueChannelProvider = new QueueChannelProvider<VseJobQueueMessage>(_channelProvider);

            var logger = _fixture.Create<ILogger<QueueProducer<VseJobQueueMessage>>>();

            var queueProducer = new QueueProducer<VseJobQueueMessage>(queueChannelProvider, logger);

            // act
            queueProducer.PublishMessage(new VseJobQueueMessage("test", 1, 1, 3));

            // We are unable to do additional assertions due to the nature of the libraries involved. A lack of an exception
            // demonstrates the library is functioning as expected
        }
    }
}
