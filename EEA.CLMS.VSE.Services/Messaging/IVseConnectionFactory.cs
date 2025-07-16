using RabbitMQ.Client;

namespace EEA.CLMS.VSE.Services.Messaging;

/// <summary>
/// Handles the management of connections to RabbitMQ
/// </summary>
public interface IVseConnectionFactory
{
    IConnection GetConnection();
}
