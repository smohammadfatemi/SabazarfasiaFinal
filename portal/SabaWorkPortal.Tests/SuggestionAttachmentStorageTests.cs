using System.Text;
using Microsoft.AspNetCore.Http;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class SuggestionAttachmentStorageTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "SabaWorkPortalTests", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task SavesPrivatePdfAndVerifiesIntegrityOnRead()
    {
        var bytes = Encoding.ASCII.GetBytes("%PDF-1.7\nEvidence test file");
        await using var source = new MemoryStream(bytes);
        var formFile = new FormFile(source, 0, bytes.Length, "attachment", "evidence.pdf");
        var storage = new SuggestionAttachmentStorage(_root);

        var saved = await storage.SaveAsync(42, formFile);
        Assert.Equal("application/pdf", saved.ContentType);
        Assert.Equal(bytes.Length, saved.Length);
        Assert.Equal(64, saved.Sha256.Length);

        await Assert.ThrowsAsync<FileNotFoundException>(() => storage.OpenReadAsync(43, saved.StorageKey, saved.Sha256));
        await Assert.ThrowsAsync<IOException>(() => storage.OpenReadAsync(42, saved.StorageKey, new string('0', 64)));

        await using var downloaded = await storage.OpenReadAsync(42, saved.StorageKey, saved.Sha256);
        using var output = new MemoryStream();
        await downloaded.CopyToAsync(output);
        Assert.Equal(bytes, output.ToArray());

        await storage.DeleteAsync(42, saved.StorageKey);
        await Assert.ThrowsAsync<FileNotFoundException>(() => storage.OpenReadAsync(42, saved.StorageKey, saved.Sha256));
    }

    [Fact]
    public async Task RejectsEvidenceLargerThanFiveMegabytes()
    {
        var bytes = new byte[SuggestionAttachmentStorage.MaximumFileSize + 1];
        await using var source = new MemoryStream(bytes);
        var formFile = new FormFile(source, 0, bytes.Length, "attachment", "large.pdf");
        var storage = new SuggestionAttachmentStorage(_root);

        await Assert.ThrowsAsync<InvalidDataException>(() => storage.SaveAsync(42, formFile));
    }

    [Fact]
    public async Task RejectsDisallowedExtensions()
    {
        var bytes = Encoding.UTF8.GetBytes("not an executable");
        await using var source = new MemoryStream(bytes);
        var formFile = new FormFile(source, 0, bytes.Length, "attachment", "malware.exe");
        var storage = new SuggestionAttachmentStorage(_root);

        await Assert.ThrowsAsync<InvalidDataException>(() => storage.SaveAsync(42, formFile));
    }

    [Fact]
    public async Task RejectsContentThatDoesNotMatchItsExtension()
    {
        var bytes = Encoding.ASCII.GetBytes("this is not a pdf");
        await using var source = new MemoryStream(bytes);
        var formFile = new FormFile(source, 0, bytes.Length, "attachment", "fake.pdf");
        var storage = new SuggestionAttachmentStorage(_root);

        await Assert.ThrowsAsync<InvalidDataException>(() => storage.SaveAsync(42, formFile));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }
}
