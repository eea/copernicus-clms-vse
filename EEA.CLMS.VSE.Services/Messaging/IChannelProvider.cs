using RabbitMQ.Client;

namespace EEA.CLMS.VSE.Services.Messaging;

/// <summary>
/// Handles the management and disposable of channels to send messages via AMQP
/// </summary>
public interface IChannelProvider
{
    IModel GetChannel();
}
