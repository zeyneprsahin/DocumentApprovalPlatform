using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace DocumentApproval.Application.Interfaces;

public record StoredFile(
    string StoragePath,
    string OriginalFileName,
    string ContentType,
    long FileSize);

public interface IFileStorage
{
    Task<StoredFile> SaveAsync(
        Stream stream,
        string originalFileName,
        long declaredLength,
        CancellationToken cancellationToken = default);

    Stream OpenRead(string storagePath);

    Task DeleteAsync(string storagePath);
}
