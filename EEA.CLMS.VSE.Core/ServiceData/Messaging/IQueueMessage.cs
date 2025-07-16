namespace EEA.CLMS.VSE.Core.ServiceData.Messaging;

public interface IQueueMessage
{
    string Task { get; }
    string MessageId { get; }
    TimeSpan TimeToLive { get; }
    Dictionary<string, object> KwArgs { get; }
    string[] Args { get; }
}
