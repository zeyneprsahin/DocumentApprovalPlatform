using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Text;
using DocumentApproval.Application.Exceptions;
using DocumentApproval.Domain.Entities;
using DocumentApproval.Infrastructure.Processing;
using DocumentApproval.Infrastructure.Storage;
using Microsoft.Extensions.Options;
using Xunit;

namespace DocumentApproval.UnitTests;

public class DocumentProcessorTests : IDisposable
{
    private readonly string _directory;
    private readonly LocalFileStorage _storage;
    private readonly DocumentProcessor _processor;

    public DocumentProcessorTests()
    {
        _directory = Path.Combine(
            Path.GetTempPath(),
            "processor-tests",
            Guid.NewGuid().ToString("N"));

        _storage = new LocalFileStorage(
            Options.Create(new FileStorageSettings
            {
                RootPath = _directory
            }));

        _processor = new DocumentProcessor(_storage);
    }

    [Fact]
    public async Task InvalidPdf_ShouldBeRejected()
    {
        byte[] data = Encoding.ASCII.GetBytes(
            "%PDF-1.7\nBroken PDF");

        using var stream = new MemoryStream(data);

        var stored = await _storage.SaveAsync(
            stream,
            "broken.pdf",
            data.Length);

        var version = new DocumentVersion(
            Guid.NewGuid(),
            1,
            stored.OriginalFileName,
            stored.StoragePath,
            stored.ContentType,
            stored.FileSize);

        await Assert.ThrowsAsync<
            FileValidationException>(() =>
                _processor.ProcessAsync(version));
    }

    [Fact]
    public async Task ValidPng_ShouldProduceCorrectHash()
    {
        byte[] data = Convert.FromBase64String(
    "iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAIAAAD91JpzAAAAFklEQVR4nGP8z8DAwMDAxMDAwMDAAAANHQEDasKb6QAAAABJRU5ErkJggg=="
);

        using var stream = new MemoryStream(data);

        var stored = await _storage.SaveAsync(
            stream,
            "pixel.png",
            data.Length);

        var version = new DocumentVersion(
            Guid.NewGuid(),
            1,
            stored.OriginalFileName,
            stored.StoragePath,
            stored.ContentType,
            stored.FileSize);

        var metadata = await _processor.ProcessAsync(
            version);

        var expectedHash = Convert.ToHexString(
            SHA256.HashData(data))
            .ToLowerInvariant();

        Assert.Equal(
            "image/png",
            metadata.ContentType);

        Assert.Equal(
            data.LongLength,
            metadata.FileSize);

        Assert.Equal(
            expectedHash,
            metadata.Sha256Hash);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(
                _directory,
                recursive: true);
        }
    }
}
