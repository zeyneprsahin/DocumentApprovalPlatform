using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.ComponentModel.DataAnnotations;

namespace DocumentApproval.Application.DTOs.Documents;

public class ApprovalRequest
{
    [Range(1, int.MaxValue)]
    public int VersionNumber { get; set; }
}

