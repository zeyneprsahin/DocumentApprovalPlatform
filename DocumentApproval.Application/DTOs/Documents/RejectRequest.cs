using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.ComponentModel.DataAnnotations;

namespace DocumentApproval.Application.DTOs.Documents;

public class RejectRequest
{
    [Range(1, int.MaxValue)]
    public int VersionNumber { get; set; }

    [Required]
    [StringLength(2000, MinimumLength = 1)]
    public string Reason { get; set; } = string.Empty;
}

