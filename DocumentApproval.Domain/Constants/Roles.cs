using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace DocumentApproval.Domain.Constants;

public static class Roles
{
    public const string Owner = "Owner";

    public const string Approver = "Approver";

    public const string Admin = "Admin";

    public static readonly string[] All =
    {
        Owner,
        Approver,
        Admin
    };
}
