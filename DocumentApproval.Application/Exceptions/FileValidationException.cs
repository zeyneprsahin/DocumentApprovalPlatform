using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace DocumentApproval.Application.Exceptions;

public class FileValidationException : Exception
{
    public FileValidationException(string message)
        : base(message)
    {
    }
}

public class FileTooLargeException : FileValidationException
{
    public FileTooLargeException(string message)
        : base(message)
    {
    }
}

