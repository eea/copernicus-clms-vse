using System.Text.Json.Serialization;

namespace EEA.CLMS.VSE.Core.Models;

/// <summary>
/// The structure of product layer steps required during validation
/// </summary>
public class ProductLayerStepConfigurationModel
{
    /// <summary>
    /// Which product layer type this relates to
    /// </summary>
    [JsonRequired]
    public ProductLayerType ProductLayerType { get; set; }

    /// <summary>
    /// The steps for a given product layer type
    /// </summary>
    public List<ProductLayerStep> ProductLayerSteps { get; set; } = new();

    public class ProductLayerStep
    {
        /// <summary>
        /// Determines the running order of a step
        /// </summary>
        [JsonRequired]
        public int Order { get; set; }

        /// <summary>
        /// Determines whether a whole should should fail and abort if this step fails
        /// </summary>
        [JsonRequired]
        public bool FailEntireJobOnStepFailure { get; set; }

        /// <summary>
        /// Indicates the task type which in turn determines whether a task should be routed to the worker
        /// </summary>
        [JsonRequired]
        public StepType StepType { get; set; }

        /// <summary>
        /// A short title for the task, used in the UI
        /// </summary>
        [JsonRequired]
        public string DisplayName { get; set; } = "";

        /// <summary>
        /// A more detailed description to provide better context
        /// </summary>
        [JsonRequired]
        public string Description { get; set; } = "";

        /// <summary>
        /// The internal name of the task, matching the python validation task
        /// which is designed to execute the workload
        /// </summary>
        public string AutomaticTaskName { get; set; } = "";

        /// <summary>
        /// The arguments that need to be passed to the remote python worker
        /// </summary>
        public Dictionary<string, string>? AutomaticTaskArguments { get; set; }

        /// <summary>
        /// Determines whether the step can be disabled during product configuration.
        /// </summary>
        [JsonRequired]
        public bool PreventDisable { get; set; }

    }
}
