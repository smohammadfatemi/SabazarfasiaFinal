using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;
namespace SabaWorkPortal.Tests;
public sealed class CorrespondenceTenantTests
{
 private sealed class Scope(int? id):ICompanyScope { public int? CompanyId {get;}=id; }
 private static PortalDbContext Db(string name,int? id)=>new(new DbContextOptionsBuilder<PortalDbContext>().UseInMemoryDatabase(name).Options,new Scope(id));
 [Fact] public async Task QueryFilter_IsolatesCompanies()
 {
  var name=Guid.NewGuid().ToString("N");
  await using(var a=Db(name,1)){a.CorrespondenceRecords.Add(new(){TrackingNumber="COR-A",Subject="A",Counterparty="A",CreatedByUserId="a"});await a.SaveChangesAsync();}
  await using(var b=Db(name,2)){b.CorrespondenceRecords.Add(new(){TrackingNumber="COR-B",Subject="B",Counterparty="B",CreatedByUserId="b"});await b.SaveChangesAsync();}
  await using var read=Db(name,1);var rows=await read.CorrespondenceRecords.ToListAsync();
  Assert.Single(rows);Assert.Equal("COR-A",rows[0].TrackingNumber);
 }
 [Fact] public async Task AddedRecord_IsStampedToCurrentCompany()
 {
  await using var db=Db(Guid.NewGuid().ToString("N"),7);
  var item=new CorrespondenceRecord{CompanyId=999,TrackingNumber="COR-STAMP",Subject="Test",Counterparty="Vendor",CreatedByUserId="u"};
  db.CorrespondenceRecords.Add(item);await db.SaveChangesAsync();Assert.Equal(7,item.CompanyId);
 }
 [Fact] public async Task MissingCompanyScope_BlocksWrites()
 {
  await using var db=Db(Guid.NewGuid().ToString("N"),null);
  db.CorrespondenceRecords.Add(new(){TrackingNumber="COR-X",Subject="Test",Counterparty="Vendor",CreatedByUserId="u"});
  await Assert.ThrowsAsync<InvalidOperationException>(()=>db.SaveChangesAsync());
 }
}