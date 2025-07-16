using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Services.Messaging;

[ExcludeFromCodeCoverage]
public class QueueingConfigurationSettings
{
    public string RabbitMqHostname => ConnectionString.Host;
    public string RabbitMqUsername => ConnectionString.UserInfo.Split(':')[0];
    public string RabbitMqPassword => ConnectionString.UserInfo.Split(':')[1];
    public int? RabbitMqPort => ConnectionString.Port;
    public Uri ConnectionString { get; set; }
    public int? RabbitMqConsumerConcurrency { get; set; }
}
