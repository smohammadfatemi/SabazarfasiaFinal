using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.IntegrationTests;

public sealed class AuditedReportLedgerSnapshotQueryIntegrationTests
{
    private sealed class Scope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    [Fact]
    public async Task AuditedLedgerSnapshot_QueryExecutesWithoutLargeAccountParameterLists()
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Portal")
            ?? throw new InvalidOperationException("A SQL Server test connection is required.");
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseSqlServer(connectionString, sql => sql.CommandTimeout(120))
            .Options;
        await using var db = new PortalDbContext(options, new Scope(1));

        var fiscalYear = new PersianCalendar().GetYear(DateTime.UtcNow);
        _ = await AuditedReportLedgerSnapshotService.GetAsync(
            db, 1, fiscalYear, CancellationToken.None);
    }

    [Fact]
    public async Task AuditedStatementResult_QueryExecutesWithoutLargeAccountParameterLists()
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Portal")
            ?? throw new InvalidOperationException("A SQL Server test connection is required.");
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseSqlServer(connectionString, sql => sql.CommandTimeout(120))
            .Options;
        await using var db = new PortalDbContext(options, new Scope(1));

        var calendar = new PersianCalendar();
        var fiscalYear = calendar.GetYear(DateTime.UtcNow);
        var fromDate = DateOnly.FromDateTime(calendar.ToDateTime(fiscalYear, 1, 1, 0, 0, 0, 0));
        var toDate = DateOnly.FromDateTime(calendar.ToDateTime(fiscalYear + 1, 1, 1, 0, 0, 0, 0).AddDays(-1));
        _ = await AuditedReportLedgerSnapshotService.GetStatementResultAsync(
            db, 1, fromDate, toDate, CancellationToken.None);
    }
}