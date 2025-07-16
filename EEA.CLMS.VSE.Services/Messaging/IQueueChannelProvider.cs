using EEA.CLMS.VSE.Core.ServiceData.Messaging;

namespace EEA.CLMS.VSE.Services.Messaging;

/// <summary>
/// Handles the creation of queues and dead letter queues for messages to be routed
/// </summary>
/// <typeparam name="TQueueMessage"></typeparam>
public interface IQueueChannelProvider<in TQueueMessage> : IChannelProvider where TQueueMessage : IQueueMessage
{ }
