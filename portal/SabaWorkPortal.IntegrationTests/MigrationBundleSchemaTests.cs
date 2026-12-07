using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.IntegrationTests;

public sealed class MigrationBundleSchemaTests
{
    private sealed class EmptyCompanyScope : ICompanyScope
    {
        public int? CompanyId => null;
    }

    [Fact]
    public async Task DatabaseHasExpectedMigrationHistoryAndQuotationSchema()
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Portal")
            ?? throw new InvalidOperationException("ConnectionStrings__Portal must target a disposable SQL Server database.");
        var expectedDatabase = Environment.GetEnvironmentVariable("PORTAL_EXPECTED_DATABASE");
        var expectedLastMigration = Environment.GetEnvironmentVariable("PORTAL_EXPECTED_LAST_MIGRATION");
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        await using var db = new PortalDbContext(options, new EmptyCompanyScope());
        var connection = db.Database.GetDbConnection();
        await connection.OpenAsync();
        try
        {
            if (!string.IsNullOrWhiteSpace(expectedDatabase))
                Assert.Equal(expectedDatabase, connection.Database);

            var applied = (await db.Database.GetAppliedMigrationsAsync()).ToArray();
            var known = (await db.Database.GetMigrationsAsync()).ToArray();
            Assert.NotEmpty(applied);
            Assert.NotEmpty(known);
            Assert.Equal(known.Take(applied.Length), applied);
            Assert.EndsWith(expectedLastMigration ?? "_AddCrmQuotations", applied[^1], StringComparison.Ordinal);

            var tableNames = new HashSet<string>(StringComparer.Ordinal);
            await using (var command = connection.CreateCommand())
            {
                command.CommandText = "SELECT [name] FROM sys.tables WHERE [schema_id] = SCHEMA_ID(N'dbo');";
                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync()) tableNames.Add(reader.GetString(0));
            }

            if (string.Equals(expectedLastMigration, "AddOfficialCorrespondenceRegistryOnCrmParity", StringComparison.Ordinal))
            {
                Assert.Contains("CrmPriceRequests", tableNames);
                Assert.DoesNotContain("CrmQuotations", tableNames);
                var pending = (await db.Database.GetPendingMigrationsAsync()).ToArray();
                Assert.Single(pending);
                Assert.EndsWith("_AddCrmQuotations", pending[0], StringComparison.Ordinal);
            }
            else
            {
                Assert.Empty(await db.Database.GetPendingMigrationsAsync());
                foreach (var table in new[]
                {
                    "CrmQuotations", "CrmQuotationLines", "CrmQuotationTechnicalSpecifications",
                    "CrmQuotationAuditEvents", "CrmQuotationApprovals"
                }) Assert.Contains(table, tableNames);
            }
        }
        finally
        {
            await connection.CloseAsync();
        }
    }
}