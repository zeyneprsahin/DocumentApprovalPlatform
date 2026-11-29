
using System.ComponentModel.DataAnnotations;

namespace DocumentApproval.API.Models;

public class UploadVersionRequest
{
    [Required]
    public IFormFile File { get; set; } = null!;
}
