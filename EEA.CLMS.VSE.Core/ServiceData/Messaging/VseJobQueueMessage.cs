using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.ServiceData.Messaging;

[ExcludeFromCodeCoverage]
public class VseJobQueueMessage : IQueueMessage
{
    public VseJobQueueMessage(string action, int jobStepId, int jobId, int version, Dictionary<string, object>? eventArgs = null)
    {
        KwArgs = new Dictionary<string, object>();
        KwArgs.Add("validation_task_name", action);
        KwArgs.Add("version", version);
        KwArgs.Add("step_id", jobStepId);
        KwArgs.Add("job_id", jobId);

        if (eventArgs == null)
        {
            return;
        }

        foreach (var arg in eventArgs)
        {
            KwArgs.Add(arg.Key, arg.Value);
        }
    }

    public string Task { get; } = "tasks.run_validation";

    public string MessageId { get; } = Guid.NewGuid().ToString();
    public TimeSpan TimeToLive { get; } = TimeSpan.FromDays(1);
    public Dictionary<string, object> KwArgs { get; }
    public string[] Args { get; } = Array.Empty<string>();
}
