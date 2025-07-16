using System.Diagnostics.CodeAnalysis;
using RabbitMQ.Client;

namespace EEA.CLMS.VSE.Services.Messaging;

[ExcludeFromCodeCoverage]
public class VseConnectionFactory : IDisposable, IVseConnectionFactory
{
    private readonly ILogger<VseConnectionFactory> _logger;
    private readonly IAsyncConnectionFactory _connectionFactory;
    private IConnection? _connection;

    public VseConnectionFactory(ILogger<VseConnectionFactory> logger, IAsyncConnectionFactory connectionFactory)
    {
        _logger = logger;
        _connectionFactory = connectionFactory;
    }

    [ExcludeFromCodeCoverage]
    public void Dispose()
    {
        try
        {
            if (_connection != null)
            {
                _connection?.Close();
                _connection?.Dispose();
            }
        }
        catch (Exception ex)
        {
            _logger.LogCritical(ex, "Unable to dispose RabbitMQ connection factory");
        }
    }

    public IConnection GetConnection()
    {
        if (_connection == null || !_connection.IsOpen)
        {
            _connection = _connectionFactory.CreateConnection();
        }

        return _connection;
    }
}
