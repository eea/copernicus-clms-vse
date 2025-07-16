using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core.ServiceData.Messaging;
using RabbitMQ.Client;
using Constants = EEA.CLMS.VSE.Core.Constants;

namespace EEA.CLMS.VSE.Services.Messaging;

[ExcludeFromCodeCoverage]
public class QueueChannelProvider<TQueueMessage> : IQueueChannelProvider<TQueueMessage> where TQueueMessage : IQueueMessage
{
    private readonly IChannelProvider _channelProvider;
    private readonly string _queueName;
    private IModel? _channel;

    public QueueChannelProvider(IChannelProvider channelProvider)
    {
        _channelProvider = channelProvider;
        _queueName = typeof(TQueueMessage).Name.Replace("Message", ""); // Remove the word message from the end, to represent the queue
    }

    public IModel GetChannel()
    {
        _channel = _channelProvider.GetChannel();
        DeclareQueueAndDeadLetter();
        return _channel;
    }

    private void DeclareQueueAndDeadLetter()
    {
        string deadLetterQueueName = $"{_queueName}{Constants.DeadletterQueue}";

        // Declare the Queue
        var queueArgs = new Dictionary<string, object>
        {
            // { "x-dead-letter-exchange", deadLetterQueueName },
            // { "x-dead-letter-routing-key", deadLetterQueueName },
            //{ "x-dead-letter-strategy", "at-least-once" }, // https://www.rabbitmq.com/quorum-queues.html#dead-lettering
            { "x-queue-type", "classic" },
            { "overflow", "reject-publish" } // Reject the message if the queue is full
        };

        CreateQueue(_queueName, queueArgs);

        // Declare the DeadLetter Queue
        // var deadLetterQueueArgs = new Dictionary<string, object>
        // {
        //     { "x-queue-type", "quorum" },
        //     { "overflow", "reject-publish" } // Reject the message if the queue is full
        // };
        //
        // CreateQueue(deadLetterQueueName, deadLetterQueueArgs);
    }

    private void CreateQueue(string queueName, Dictionary<string, object> queueArgs)
    {
        _channel.ExchangeDeclare(queueName, ExchangeType.Direct, true);
        _channel.QueueDeclare(queueName, true, false, false, queueArgs);
        _channel.QueueBind(queueName, queueName, queueName, null);
    }
}
