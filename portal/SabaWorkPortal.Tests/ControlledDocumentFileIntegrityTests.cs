using System.Security.Cryptography;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ControlledDocumentFileIntegrityTests
{
    [Fact]
    public void ResolvesFileWhenCompanySizeAndSha256Match()
    {
        using var fixture = new DocumentFixture();
        var doc = fixture.CreateDocument();

        var valid = ControlledDocumentFileIntegrity.TryResolveVerifiedFile(
            fixture.Root, fixture.CompanyId, doc, out var path);

        Assert.True(valid);
        Assert.Equal(fixture.FilePath, path);
    }

    [Fact]
    public void RejectsFileWhenCompanyDoesNotMatch()
    {
        using var fixture = new DocumentFixture();
        var doc = fixture.CreateDocument();

        Assert.False(ControlledDocumentFileIntegrity.TryResolveVerifiedFile(
            fixture.Root, fixture.CompanyId + 1, doc, out _));
    }

    [Fact]
    public void RejectsTamperedFile()
    {
        using var fixture = new DocumentFixture();
        var doc = fixture.CreateDocument();
        File.AppendAllText(fixture.FilePath, "tampered");

        Assert.False(ControlledDocumentFileIntegrity.TryResolveVerifiedFile(
            fixture.Root, fixture.CompanyId, doc, out _));
    }

    [Fact]
    public void RejectsFileSizeMismatch()
    {
        using var fixture = new DocumentFixture();
        var doc = fixture.CreateDocument();
        doc.FileSize++;

        Assert.False(ControlledDocumentFileIntegrity.TryResolveVerifiedFile(
            fixture.Root, fixture.CompanyId, doc, out _));
    }

    [Fact]
    public void RejectsPathTraversal()
    {
        using var fixture = new DocumentFixture();
        var doc = fixture.CreateDocument();
        doc.StoredFileName = ".." + Path.DirectorySeparatorChar + "outside.pdf";

        Assert.False(ControlledDocumentFileIntegrity.TryResolveVerifiedFile(
            fixture.Root, fixture.CompanyId, doc, out _));
    }

    [Theory]
    [InlineData(".pdf", "255044462D312E37", true)]
    [InlineData(".pdf", "4D5A78787878", false)]
    [InlineData(".doc", "D0CF11E0A1B11AE1", true)]
    [InlineData(".xls", "D0CF11E0A1B11AE1", true)]
    [InlineData(".docx", "504B0304", true)]
    [InlineData(".xlsx", "504B0304", true)]
    [InlineData(".odt", "504B0304", true)]
    [InlineData(".ods", "504B0304", true)]
    [InlineData(".docx", "4D5A9000", false)]
    [InlineData(".exe", "4D5A9000", false)]
    public void ChecksFileSignatureAgainstExtension(string extension, string headerHex, bool expected)
    {
        var header = Convert.FromHexString(headerHex);
        Assert.Equal(expected, ControlledDocumentFileIntegrity.IsAllowedSignature(extension, header));
    }

    [Fact]
    public void MapsContentTypeFromTrustedExtension()
    {
        Assert.Equal("application/pdf", ControlledDocumentFileIntegrity.GetContentType(".pdf"));
        Assert.Equal("application/octet-stream", ControlledDocumentFileIntegrity.GetContentType(".exe"));
    }

    [Fact]
    public void RejectsFileWhenExtensionDoesNotMatchSignature()
    {
        using var fixture = new DocumentFixture();
        var doc = fixture.CreateDocument();
        doc.OriginalFileName = "document.docx";

        Assert.False(ControlledDocumentFileIntegrity.TryResolveVerifiedFile(
            fixture.Root, fixture.CompanyId, doc, out _));
    }
    private sealed class DocumentFixture : IDisposable
    {
        public int CompanyId { get; } = 23;
        public string Root { get; } = Path.Combine(Path.GetTempPath(), "controlled-doc-tests", Guid.NewGuid().ToString("N"));
        public string StoredName { get; } = "document.pdf";
        public byte[] Content { get; } = "%PDF-1.7 test document"u8.ToArray();
        public string FilePath => Path.Combine(Root, "ControlledDocuments", CompanyId.ToString(), StoredName);

        public ControlledDocument CreateDocument()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllBytes(FilePath, Content);
            return new ControlledDocument
            {
                CompanyId = CompanyId,
                StoredFileName = StoredName,
                OriginalFileName = "document.pdf",
                FileSize = Content.Length,
                Sha256 = Convert.ToHexString(SHA256.HashData(Content))
            };
        }

        public void Dispose()
        {
            if (Directory.Exists(Root))
                Directory.Delete(Root, recursive: true);
        }
    }
}
