using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Data;

/// <summary>
/// Design-time factory for EF migration scaffolding only.
/// Runtime database configuration continues to come from the deployment secret store.
/// </summary>
public sealed class PortalDbContextFactory : IDesignTimeDbContextFactory<PortalDbContext>
{
    private sealed class DesignTimeCompanyScope : ICompanyScope
    {
        public int? CompanyId => null;
    }

    public PortalDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=SabaWorkPortal_MigrationDesign;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        return new PortalDbContext(options, new DesignTimeCompanyScope());
    }
}
