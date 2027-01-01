using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ControlledDocumentIntelligenceServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void FlagsDocumentsWaitingForApprovalMoreThanSevenDays()
    {
        var doc = ValidDocument();
        doc.Status = "PendingApproval";
        doc.UploadedAtUtc = Now.AddDays(-8);

        var result = ControlledDocumentIntelligenceService.Analyze([doc], [], Now);

        Assert.Contains(result, x => x.Severity == "critical" && x.Target == "#catalog");
    }

    [Fact]
    public void FlagsStalledRevisionRequests()
    {
        var request = new DocumentChangeRequest
        {
            Id = 4, CompanyId = 2, ControlledDocumentId = 10,
            Status = "ApprovedForRevision", RequestedAtUtc = Now.AddDays(-9)
        };

        var result = ControlledDocumentIntelligenceService.Analyze([ValidDocument()], [request], Now);

        Assert.Contains(result, x => x.Target == "#change-requests" && x.Severity == "warning");
    }

    [Fact]
    public void FlagsMissingFileIntegrityHash()
    {
        var doc = ValidDocument();
        doc.Sha256 = "";

        var result = ControlledDocumentIntelligenceService.Analyze([doc], [], Now);

        Assert.Contains(result, x => x.Severity == "critical" && x.Target == "#catalog");
    }

    [Fact]
    public void ReturnsHealthyStateWhenNoRuleIsTriggered()
    {
        var doc = ValidDocument();
        doc.Status = "Approved";
        doc.IsCurrent = true;
        doc.UploadedAtUtc = Now.AddDays(-1);

        var result = ControlledDocumentIntelligenceService.Analyze([doc], [], Now);

        Assert.Single(result);
        Assert.Equal("success", result[0].Severity);
    }

    private static ControlledDocument ValidDocument() => new()
    {
        Id = 10,
        CompanyId = 2,
        DocumentCode = "QMS-001",
        Title = "Controlled procedure",
        DocumentType = "Procedure",
        Version = "1.0",
        Status = "Approved",
        OriginalFileName = "procedure.pdf",
        StoredFileName = "8f8f2a.pdf",
        ContentType = "application/pdf",
        Sha256 = new string('a', 64),
        FileSize = 1024,
        UploadedByUserId = "user-1",
        UploadedAtUtc = Now.AddDays(-1),
        IsCurrent = true
    };
}
