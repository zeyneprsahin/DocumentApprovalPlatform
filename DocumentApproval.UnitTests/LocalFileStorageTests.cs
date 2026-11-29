using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DocumentApproval.Application.Exceptions;
using DocumentApproval.Infrastructure.Storage;
using Microsoft.Extensions.Options;
using Xunit;

namespace DocumentApproval.UnitTests;

public class LocalFileStorageTests : IDisposable
{
    private readonly string _testDirectory;
    private readonly LocalFileStorage _storage;

    public LocalFileStorageTests()
    {
        _testDirectory = Path.Combine(
            Path.GetTempPath(),
            "document-tests",
            Guid.NewGuid().ToString("N"));

        _storage = new LocalFileStorage(
            Options.Create(new FileStorageSettings
            {
                RootPath = _testDirectory,
                MaxFileSizeBytes = 1024
            }));
    }

    [Fact]
    public async Task PdfSignature_ShouldBeAccepted()
    {
        byte[] data = Encoding.ASCII.GetBytes(
            "%PDF-1.7\nTest content\n%%EOF");

        using var stream = new MemoryStream(data);

        var result = await _storage.SaveAsync(
            stream, "test.pdf", data.Length);

        Assert.Equal(
            "application/pdf",
            result.ContentType);

        Assert.Equal(
            data.LongLength,
            result.FileSize);

        Assert.True(File.Exists(
            Path.Combine(
                _testDirectory,
                result.StoragePath)));
    }

    [Fact]
    public async Task FakePdf_ShouldBeRejected()
    {
        byte[] data = Encoding.UTF8.GetBytes(
            "This is not a PDF");

        using var stream = new MemoryStream(data);

        await Assert.ThrowsAsync<
            FileValidationException>(() =>
                _storage.SaveAsync(
                    stream, "fake.pdf", data.Length));
    }

    [Fact]
    public async Task UnsupportedExtension_ShouldBeRejected()
    {
        byte[] data = Encoding.UTF8.GetBytes(
            "%PDF-1.7");

        using var stream = new MemoryStream(data);

        await Assert.ThrowsAsync<
            FileValidationException>(() =>
                _storage.SaveAsync(
                    stream, "test.exe", data.Length));
    }

    [Fact]
    public async Task OversizedFile_ShouldBeRejected()
    {
        byte[] data = new byte[2048];

        using var stream = new MemoryStream(data);

        await Assert.ThrowsAsync<
            FileTooLargeException>(() =>
                _storage.SaveAsync(
                    stream, "large.pdf", data.Length));
    }

    [Fact]
    public async Task EmptyFile_ShouldBeRejected()
    {
        using var stream = new MemoryStream();

        await Assert.ThrowsAsync<
            FileValidationException>(() =>
                _storage.SaveAsync(
                    stream, "empty.pdf", 0));
    }

    [Fact]
    public async Task PathTraversalName_ShouldBeRejected()
    {
        byte[] data = Encoding.ASCII.GetBytes(
            "%PDF-1.7");

        using var stream = new MemoryStream(data);

        await Assert.ThrowsAsync<
            FileValidationException>(() =>
                _storage.SaveAsync(
                    stream,
                    "../outside.pdf",
                    data.Length));
    }

    [Fact]
    public async Task SameFileName_ShouldCreateUniqueKeys()
    {
        byte[] data = Encoding.ASCII.GetBytes(
            "%PDF-1.7");

        using var first = new MemoryStream(data);

        using var second = new MemoryStream(data);

        var a = await _storage.SaveAsync(
            first, "same.pdf", data.Length);

        var b = await _storage.SaveAsync(
            second, "same.pdf", data.Length);

        Assert.NotEqual(
            a.StoragePath,
            b.StoragePath);
    }

    [Fact]
    public void UnsafeStoragePath_ShouldBeRejected()
    {
        Assert.Throws<InvalidOperationException>(() =>
            _storage.OpenRead("../secret.pdf"));
    }

    [Fact]
    public async Task StoredFile_ShouldPreserveContent()
    {
        byte[] data = Encoding.ASCII.GetBytes(
            "%PDF-1.7\nOriginal bytes");

        using var input = new MemoryStream(data);

        var stored = await _storage.SaveAsync(
            input, "test.pdf", data.Length);

        using var output =
            _storage.OpenRead(stored.StoragePath);

        using var result = new MemoryStream();

        await output.CopyToAsync(result);

        Assert.Equal(data, result.ToArray());
    }

    public void Dispose()
    {
        if (Directory.Exists(_testDirectory))
        {
            Directory.Delete(
                _testDirectory,
                recursive: true);
        }
    }
}
