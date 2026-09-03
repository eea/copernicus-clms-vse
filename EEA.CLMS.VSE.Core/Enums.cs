using System.ComponentModel;

namespace EEA.CLMS.VSE.Core;

public enum ApplicationUserType
{
    [Description("Administrator")]
    Administrator,
    [Description("Administrator (invited)")]
    InvitedAdministrator,
    [Description("User")]
    User,
    [Description("User (invited)")]
    InvitedUser
}

public enum ActionType
{
    [Description("Edit")]
    Edit,
    [Description("View")]
    View,
    [Description("Delete")]
    Delete,
    [Description("History")]
    History,
    [Description("Comment")]
    Comment,
    [Description("Show Results")]
    ShowResults,
    [Description("Show Error")]
    ShowError,
    [Description("Resend Invite")]
    ResendInvite,
    [Description("Download")]
    Download,
    [Description("Download Results")]
    DownloadResults,
}

public enum GenericTableColumnType
{
    Text,
    Enum,
    Date,
    Link,
    Actions,
    Checkbox
}

public enum ProductLayerType
{
    [Description("Continuous Raster")]
    ContinuousRaster,
    [Description("Categorical Raster")]
    CategoricalRaster,
    [Description("Categorical Vector")]
    CategoricalVector,
    [Description("GRAMD")]
    GRAMD,
}

public enum Status
{
    [Description("Started")]
    Started,
    [Description("Complete")]
    Complete,
    [Description("Pending")]
    Pending,
    [Description("Skipped")]
    Skipped,
    [Description("Failed")]
    Failed,
    [Description("Aborted")]
    Aborted
}

public enum FileType
{
    [Description("Boundary data")]
    Boundary,
    [Description("Blind validation data")]
    BlindValidation,
    [Description("Plausibility dataset")]
    PlausibilityValidation,
    [Description("Extracted blind validation data")]
    ExtractedBlindValidation,
    [Description("Extracted plausibility dataset")]
    ExtractedPlausibilityValidation,
    [Description("QC tool output")]
    QCToolOutput,
    [Description("Supporting documentation")]
    SupportingDocumentation,
    [Description("Usability report")]
    UsabilityReport,
    [Description("Validation report")]
    ValidationReport,
    [Description("PNG")]
    OutputPng,
    [Description("CSV")]
    OutputCsv,
    [Description("DOCX")]
    OutputDocx,
    [Description("Zip")]
    OutputZip,
    [Description("Report style document")]
    ReportStyleDocument
}

public enum S3DatasetLocation
{
    /// <summary>
    /// The S3 bucket where all data is uploaded by users of the VSE.
    /// Content includes validation dataset, reports etc.
    /// </summary>
    InternalDataBucket,

    /// <summary>
    /// The S3 bucket that is hosted by the VSE which contains
    /// product layers to be validated
    /// </summary>
    InternalProductLayerBucket
}

public enum StepType
{
    [Description("Automatic")]
    Automatic,
    [Description("Manual")]
    Manual
}

public enum ActivityType
{
    UploadFile,
    ObjectCreated,
    StepEnabled,
    StepDisabled,
    CommentAdded,
    ValidationDatasetCreated,
    JobStepStarted,
    JobStepComplete,
    JobStepIncomplete,
    JobStepFailed,
    JobStepSkipped,
    JobCreated,
    JobStarted,
    JobComplete,
    JobFailed,
    JobAborted

}

public enum ModalSize
{
    [Description("")]
    Medium,

    [Description("modal-lg")]
    Large,

    [Description("modal-xl")]
    ExtraLarge
}

public enum EstimatorMethod
{
    [Description("Stratified Estimator")]
    StratifiedEstimator,
    [Description("Ratio Estimator with Indicator Function")]
    RatioEstimatorWithIndicatorFunction
}
