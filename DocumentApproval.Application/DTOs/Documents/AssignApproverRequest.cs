using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;

namespace DocumentApproval.Application.DTOs.Documents;

public class AssignApproverRequest
{
    [Required]
    [StringLength(450)]
    public string ApproverId { get; set; }
        = string.Empty;
}

