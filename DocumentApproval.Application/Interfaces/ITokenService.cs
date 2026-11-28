using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using DocumentApproval.Application.DTOs.Auth;

namespace DocumentApproval.Application.Interfaces;

public interface ITokenService
{
    AuthResponse GenerateToken(
        string userId,
        string email,
        string fullName,
        IList<string> roles);
}
