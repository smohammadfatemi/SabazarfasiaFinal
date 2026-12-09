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
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=SabaWorkPortal_DesignTime;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        return new PortalDbContext(options, new DesignTimeCompanyScope());
    }

    private sealed class DesignTimeCompanyScope : ICompanyScope
    {
        public int? CompanyId => null;
    }
}

[executed on device: Portal (0e727ccb-1e0f-41e8-ab49-c729c80f35d0)]