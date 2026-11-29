using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
namespace SabaWorkPortal.Data;
public class PortalDbContext(DbContextOptions<PortalDbContext> options, ICompanyScope scope) : IdentityDbContext<PortalUser>(options)
{
    public int? CurrentCompanyId => scope.CompanyId;
    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<WorkProject> Projects => Set<WorkProject>();
    public DbSet<ProjectTask> ProjectTasks => Set<ProjectTask>();
    public DbSet<PortalModule> PortalModules => Set<PortalModule>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<UserCompanyMembership> CompanyMemberships => Set<UserCompanyMembership>();
    public DbSet<CompanyModuleSetting> CompanyModuleSettings => Set<CompanyModuleSetting>();
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<Company>().HasIndex(x=>x.Code).IsUnique();
        builder.Entity<UserCompanyMembership>().HasIndex(x=>new{x.UserId,x.CompanyId}).IsUnique();
        builder.Entity<CompanyModuleSetting>().HasIndex(x=>new{x.CompanyId,x.ModuleKey}).IsUnique();
        builder.Entity<ServiceRequest>().HasQueryFilter(x=>CurrentCompanyId!=null && x.CompanyId==CurrentCompanyId);
        builder.Entity<WorkProject>().HasQueryFilter(x=>CurrentCompanyId!=null && x.CompanyId==CurrentCompanyId);
        builder.Entity<ProjectTask>().HasQueryFilter(x=>CurrentCompanyId!=null && x.CompanyId==CurrentCompanyId);
        builder.Entity<CompanyModuleSetting>().HasQueryFilter(x=>CurrentCompanyId!=null && x.CompanyId==CurrentCompanyId);
    }
}