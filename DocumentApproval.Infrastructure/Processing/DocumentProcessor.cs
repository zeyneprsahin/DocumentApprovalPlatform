using DocumentApproval.Application.Exceptions;
using DocumentApproval.Application.Interfaces;
using DocumentApproval.Application.Models;
using DocumentApproval.Domain.Entities;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UglyToad.PdfPig;

namespace DocumentApproval.Infrastructure.Processing;

public class DocumentProcessor : IDocumentProcessor
{
    private const int MaxBytes = 10 * 1024 * 1024;

    private const long MaxImagePixels = 20_000_000;

    private const int MaxPdfPages = 500;

    private readonly IFileStorage _storage;

    public DocumentProcessor(IFileStorage storage)
    {
        _storage = storage;
    }

    public async Task<DocumentMetadata> ProcessAsync(
        DocumentVersion version,
        CancellationToken cancellationToken = default)
    {
        await using var stream =
            _storage.OpenRead(version.StoragePath);

        using var memory = new MemoryStream();

        byte[] buffer = new byte[81920];

        int count;

        while ((count = await stream.ReadAsync(
            buffer.AsMemory(),
            cancellationToken)) > 0)
        {
            if (memory.Length + count > MaxBytes)
            {
                throw new FileValidationException(
                    "FILE_TOO_LARGE");
            }

            await memory.WriteAsync(
                buffer.AsMemory(0, count),
                cancellationToken);
        }

        byte[] data = memory.ToArray();

        if (data.Length == 0 ||
            data.LongLength != version.FileSize)
        {
            throw new FileValidationException(
                "FILE_SIZE_MISMATCH");
        }

        cancellationToken.ThrowIfCancellationRequested();

        string contentType = ValidateContent(
            data,
            version.ContentType,
            cancellationToken);

        string hash = Convert.ToHexString(
            SHA256.HashData(data))
            .ToLowerInvariant();

        return new DocumentMetadata(
            contentType,
            data.LongLength,
            hash);
    }

    private static string ValidateContent(
        byte[] data,
        string expectedContentType,
        CancellationToken cancellationToken)
    {
        try
        {
            if (expectedContentType == "application/pdf")
            {
                if (!data.AsSpan().StartsWith("%PDF-"u8))
                {
                    throw new FileValidationException(
                        "INVALID_PDF_SIGNATURE");
                }

                using var pdf = PdfDocument.Open(data);

                if (pdf.NumberOfPages < 1 ||
                    pdf.NumberOfPages > MaxPdfPages)
                {
                    throw new FileValidationException(
                        "INVALID_PDF_PAGE_COUNT");
                }

                for (int i = 1; i <= pdf.NumberOfPages; i++)
                {
                    cancellationToken
                        .ThrowIfCancellationRequested();

                    var page = pdf.GetPage(i);

                    _ = page.Text;
                }

                return "application/pdf";
            }

            if (expectedContentType is
                "image/png" or "image/jpeg")
            {
                var format = Image.DetectFormat(data);

                if (!string.Equals(
                        format.DefaultMimeType,
                        expectedContentType,
                        StringComparison.OrdinalIgnoreCase))
                {
                    throw new FileValidationException(
                        "IMAGE_TYPE_MISMATCH");
                }

                var info = Image.Identify(data);

                if (info.Width <= 0 ||
                    info.Height <= 0 ||
                    (long)info.Width * info.Height >
                        MaxImagePixels)
                {
                    throw new FileValidationException(
                        "IMAGE_DIMENSION_LIMIT");
                }

                using var image = Image.Load(
                    new DecoderOptions
                    {
                        MaxFrames = 1
                    },
                    data);

                return format.DefaultMimeType;
            }

            throw new FileValidationException(
                "UNSUPPORTED_CONTENT_TYPE");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (FileValidationException)
        {
            throw;
        }
        catch (Exception ex)
            when (ex is not OutOfMemoryException)
        {
            throw new FileValidationException(
                "INVALID_DOCUMENT_CONTENT");
        }
    }
}
