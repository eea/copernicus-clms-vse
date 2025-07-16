using EEA.CLMS.VSE.Core.ServiceData.Messaging;
using EEA.CLMS.VSE.Services.Messaging;
using RabbitMQ.Client;

namespace EEA.CLMS.VSE.Web.Extensions;

public static class MessagingContainerBuilderExtensions
{
    public static void AddQueueing(this IHostApplicationBuilder builder, QueueingConfigurationSettings settings)
    {
        builder.Services.AddSingleton(settings);

        builder.Services.AddSingleton<IAsyncConnectionFactory>(provider =>
        {
            var factory = new ConnectionFactory
            {
                UserName = settings.RabbitMqUsername,
                Password = settings.RabbitMqPassword,
                HostName = settings.RabbitMqHostname,
                Port = settings.RabbitMqPort.GetValueOrDefault(),

                DispatchConsumersAsync = true,
                AutomaticRecoveryEnabled = true,

                // defines concurrency limits in RabbitMQ
                ConsumerDispatchConcurrency = settings.RabbitMqConsumerConcurrency.GetValueOrDefault()
            };

            return factory;
        });

        // Connections need to be long-lived, so the connection factory is registered as a singleton
        // https://www.rabbitmq.com/dotnet-api-guide.html#connecting and https://www.rabbitmq.com/dotnet-api-guide.html#concurrency-thread-usage
        builder.Services.AddSingleton<IVseConnectionFactory, VseConnectionFactory>();

        // Channels should not be shared betwseen threads
        // https://www.rabbitmq.com/dotnet-api-guide.html#concurrency-channel-sharing
        builder.Services.AddScoped<IChannelProvider, ChannelProvider>();
        builder.Services.AddScoped(typeof(IQueueChannelProvider<>), typeof(QueueChannelProvider<>));
        builder.Services.AddScoped(typeof(IQueueProducer<>), typeof(QueueProducer<>));
    }
}
