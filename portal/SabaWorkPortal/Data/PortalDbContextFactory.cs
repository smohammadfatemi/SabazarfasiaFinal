using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Data;

/// <summary>
/// Provides a non-production SQL Server model for EF tooling. It never opens a
/// connection and contains no production credentials.
/// </summary>
public sealed class PortalDbContextFactory : IDesignTimeDbContextFactory<PortalDbContext>
{
    public PortalDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("SABA_EF_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = "Server=(localdb)\\mssqllocaldb;Database=SabaWorkPortal_DesignTime;Trusted_Connection=True;TrustServerCertificate=True";
        }
        else
        {
            var parsed = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString);
            if (!parsed.DataSource.Contains("SQLEXPRESS", StringComparison.OrdinalIgnoreCase) ||
                !parsed.InitialCatalog.EndsWith("_QA", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("SABA_EF_CONNECTION_STRING is restricted to a local SQLEXPRESS database ending in _QA.");
            }
        }

        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new PortalDbContext(options, new DesignTimeCompanyScope());
    }

    private sealed class DesignTimeCompanyScope : ICompanyScope
    {
        public int? CompanyId => null;
    }
}
