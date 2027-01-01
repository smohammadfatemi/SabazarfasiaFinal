using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class MoadianSimulationGuardTests
{
    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("Simulation", true)]
    [InlineData("Failed", false)]
    [InlineData("Prepared", false)]
    [InlineData("Submitted", false)]
    [InlineData("Unknown", false)]
    [InlineData("Accepted", false)]
    [InlineData("Rejected", false)]
    [InlineData("Processing", false)]
    public void CanSimulateStatus_OnlyAllowsNewOrAlreadyLocalSimulation(string? status, bool expected)
    {
        Assert.Equal(expected, MoadianInvoiceWorkflowService.CanSimulateStatus(status));
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("Simulation", true)]
    [InlineData("Failed", true)]
    [InlineData("Prepared", false)]
    [InlineData("Submitted", false)]
    [InlineData("Unknown", false)]
    [InlineData("Accepted", false)]
    [InlineData("Rejected", false)]
    [InlineData("Processing", false)]
    public void CanSubmitLiveStatus_DoesNotAllowDuplicateOrUncertainExternalSubmissions(string? status, bool expected)
    {
        Assert.Equal(expected, MoadianInvoiceWorkflowService.CanSubmitLiveStatus(status));
    }

    [Fact]
    public void EnsureExternalInquiryAllowed_RejectsLocalSimulationStatus()
    {
        var submission = new MoadianInvoiceSubmission
        {
            TaxId = "SIM-42-LOCAL",
            Status = "Simulation"
        };

        var exception = Assert.Throws<InvalidOperationException>(
            () => MoadianInvoiceWorkflowService.EnsureExternalInquiryAllowed(submission));

        Assert.Contains("آزمون داخلی", exception.Message);
    }

    [Fact]
    public void EnsureExternalInquiryAllowed_RejectsSimulationIdentifierEvenIfStatusWasChanged()
    {
        var submission = new MoadianInvoiceSubmission
        {
            TaxId = "SIM-42-LOCAL",
            Status = "Submitted"
        };

        Assert.Throws<InvalidOperationException>(
            () => MoadianInvoiceWorkflowService.EnsureExternalInquiryAllowed(submission));
    }

    [Fact]
    public void EnsureExternalInquiryAllowed_AllowsRealTaxIdentifier()
    {
        var submission = new MoadianInvoiceSubmission
        {
            TaxId = "REAL-TAX-ID",
            Status = "Submitted"
        };

        MoadianInvoiceWorkflowService.EnsureExternalInquiryAllowed(submission);
    }
}
