
using System.ComponentModel.DataAnnotations;

namespace DocumentApproval.API.Models;

public class UploadDocumentRequest
{
    [Required]
    [StringLength(250)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public IFormFile File { get; set; } = null!;
}

