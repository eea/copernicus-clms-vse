using System.Globalization;
using System.Text.Json;
using EEA.CLMS.VSE.Core.CustomExceptions;
using EEA.CLMS.VSE.Core.ServiceData.Messaging;
using RabbitMQ.Client;

namespace EEA.CLMS.VSE.Services.Messaging;

public class QueueProducer<TQueueMessage> : IQueueProducer<TQueueMessage> where TQueueMessage : IQueueMessage
{
    private readonly ILogger<QueueProducer<TQueueMessage>> _logger;
    private readonly string _queueName;
    private readonly IModel _channel;

    public QueueProducer(IQueueChannelProvider<TQueueMessage> channelProvider, ILogger<QueueProducer<TQueueMessage>> logger)
    {
        _logger = logger;
        _channel = channelProvider.GetChannel();
        _queueName = typeof(TQueueMessage).Name.Replace("Message", ""); // Remove the word message from the end, to represent the queue
    }

    public void PublishMessage(TQueueMessage message)
    {
        if (Equals(message, default(TQueueMessage)))
        {
            throw new ArgumentNullException(nameof(message));
        }

        if (message.TimeToLive.Ticks <= 0)
        {
            throw new MessagingException($"{nameof(message.TimeToLive)} cannot be zero or negative");
        }

        try
        {
            byte[] serializedMessage = SerializeMessage(message);

            var properties = _channel.CreateBasicProperties();
            properties.Persistent = true;
            properties.Type = _queueName;
            properties.Expiration = message.TimeToLive.TotalMilliseconds.ToString(CultureInfo.InvariantCulture);
            properties.CorrelationId = message.MessageId;
            properties.ContentType = "application/json";
            properties.ContentEncoding = "utf-8";

            properties.Headers = new Dictionary<string, object>();
            properties.Headers.Add("task", message.Task);
            properties.Headers.Add("id", message.MessageId);

            _channel.BasicPublish(_queueName, _queueName, properties, serializedMessage);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, ex.Message);
            throw new MessagingException(ex.Message);
        }
    }

    private static byte[] SerializeMessage(TQueueMessage message)
    {
        // see https://docs.celeryq.dev/en/v5.4.0/internals/protocol.html#version-2 for format
        object?[] arguments =
        {
            message.Args, // args
            message.KwArgs, // kwargs
            null // options
        };

        return JsonSerializer.SerializeToUtf8Bytes(arguments);
    }
}
