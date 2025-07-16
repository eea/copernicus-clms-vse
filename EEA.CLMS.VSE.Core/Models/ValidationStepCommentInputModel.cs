using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core.Extensions;

namespace EEA.CLMS.VSE.Core.Models;

/// <summary>
/// Defines the client-provided information required to create a new comment for a validation step
/// </summary>
[ExcludeFromCodeCoverage]
public class ValidationStepCommentInputModel
{
    [Required(ErrorMessage = "Please enter a comment.")]
    public string CommentText { get; set; } = string.Empty;
}
