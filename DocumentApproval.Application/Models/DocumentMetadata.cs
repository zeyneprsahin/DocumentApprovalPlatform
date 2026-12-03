using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace DocumentApproval.Application.Models;

public record DocumentMetadata(
    string ContentType,
    long FileSize,
    string Sha256Hash);
