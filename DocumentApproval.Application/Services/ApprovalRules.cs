using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DocumentApproval.Domain.Entities;
using DocumentApproval.Domain.Enums;

namespace DocumentApproval.Application.Services;

public static class ApprovalRules
{
    public static bool CanDecide(
        Document document,
        DocumentVersion version,
        string approverId,
        bool hasApproverRole,
        bool isAssigned)
    {
        return hasApproverRole &&
               isAssigned &&
               !string.IsNullOrWhiteSpace(approverId) &&
               document.OwnerId != approverId &&
               version.DocumentId == document.Id &&
               version.VersionNumber ==
                   document.CurrentVersionNumber &&
               version.ProcessingStatus ==
                   ProcessingStatus.Completed &&
               document.ApprovalStatus ==
                   ApprovalStatus.Pending;
    }
}
