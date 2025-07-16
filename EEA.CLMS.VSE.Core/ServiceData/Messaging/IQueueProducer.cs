namespace EEA.CLMS.VSE.Core.ServiceData.Messaging;

public interface IQueueProducer<in TQueueMessage> where TQueueMessage : IQueueMessage
{
    void PublishMessage(TQueueMessage message);
}
