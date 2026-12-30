using System.ComponentModel.DataAnnotations;
using AITEMS.Domain.Entities;

namespace AITEMS.Web.Models.Requests;

/// <summary>The popup that asks why a leave or permission request is declined.</summary>
public class DeclineFormModel
{
    public Guid Id { get; set; }

    /// <summary>A line describing the request being declined.</summary>
    public string? Summary { get; set; }

    [Required(ErrorMessage = "Enter the reason for declining.")]
    [StringLength(RequestBase.DeclineReasonMaxLength, ErrorMessage = "Use at most {1} characters.")]
    [Display(Name = "Reason for declining")]
    public string? Reason { get; set; }
}
