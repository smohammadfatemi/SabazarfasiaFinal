using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Data;

public sealed class PortalDesignTimeFactory : IDesignTimeDbContextFactory<PortalDbContext>
{
    public PortalDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Portal");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            if (!OperatingSystem.IsWindows())
                throw new InvalidOperationException("Set ConnectionStrings__Portal before running EF Core tooling on non-Windows platforms.");

            connectionString = "Server=(localdb)\mssqllocaldb;Database=SabaWorkPortalDesignTime;Trusted_Connection=True;TrustServerCertificate=True";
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
