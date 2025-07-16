using System.Diagnostics.CodeAnalysis;
using RabbitMQ.Client;

namespace EEA.CLMS.VSE.Services.Messaging;

[ExcludeFromCodeCoverage]
public sealed class ChannelProvider : IDisposable, IChannelProvider
{
    private readonly IVseConnectionFactory _vseConnectionFactory;
    private readonly ILogger<ChannelProvider> _logger;
    private IModel? _model;

    public ChannelProvider(IVseConnectionFactory vseConnectionFactory, ILogger<ChannelProvider> logger)
    {
        _vseConnectionFactory = vseConnectionFactory;
        _logger = logger;
    }

    public IModel GetChannel()
    {
        if (_model == null || !_model.IsOpen)
        {
            _model = _vseConnectionFactory.GetConnection().CreateModel();
        }

        return _model;
    }

    public void Dispose()
    {
        try
        {
            _model?.Close();
            _model?.Dispose();
        }
        catch (Exception ex)
        {
            _logger.LogCritical(ex, "Unable to dispose RabbitMQ channel provider");
        }
    }
}
