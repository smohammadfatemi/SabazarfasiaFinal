using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
namespace SabaWorkPortal.Pages.Correspondence;
[Authorize]
public sealed class IndexModel(PortalDbContext db) : PageModel
{
 public IReadOnlyList<CorrespondenceRecord> Records { get; private set; } = [];
 [BindProperty] public CorrespondenceDirection Direction { get; set; }
 [BindProperty] public string Subject { get; set; } = "";
 [BindProperty] public string Counterparty { get; set; } = "";
 [BindProperty] public string? ExternalReference { get; set; }
 [BindProperty] public string? Department { get; set; }
 [BindProperty] public string? Body { get; set; }
 [BindProperty] public CorrespondencePriority Priority { get; set; }
 [BindProperty] public bool IsConfidential { get; set; }
 public string? Notice { get; private set; }
 private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
 public async Task<IActionResult> OnGetAsync()
 {
  if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
  if (db.CurrentCompanyId is not > 0) return Forbid();
  if (!await db.CompanyMemberships.AnyAsync(x=>x.CompanyId==db.CurrentCompanyId && x.UserId==UserId && x.IsActive)) return Forbid();
  Records=await db.CorrespondenceRecords.AsNoTracking().OrderByDescending(x=>x.RegisteredAtUtc).Take(250).ToListAsync();
  Notice=TempData["Notice"] as string; return Page();
 }
 public async Task<IActionResult> OnPostRegisterAsync()
 {
  if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
  if (db.CurrentCompanyId is not > 0) return Forbid();
  if (!await db.CompanyMemberships.AnyAsync(x=>x.CompanyId==db.CurrentCompanyId && x.UserId==UserId && x.IsActive)) return Forbid();
  Subject=(Subject??"").Trim(); Counterparty=(Counterparty??"").Trim();
  if (!Enum.IsDefined(Direction)||!Enum.IsDefined(Priority)||Subject.Length is <3 or >200||Counterparty.Length is <2 or >160) return BadRequest();
  var now=DateTime.UtcNow;
  var item=new CorrespondenceRecord { TrackingNumber=$"COR-{now:yyyyMMdd}-{Guid.NewGuid():N}"[..21].ToUpperInvariant(), Direction=Direction, Subject=Subject, Counterparty=Counterparty, ExternalReference=ExternalReference?.Trim(), Department=Department?.Trim(), Body=Body?.Trim(), CreatedByUserId=UserId, Priority=Priority, IsConfidential=IsConfidential, RegisteredAtUtc=now, UpdatedAtUtc=now };
  db.CorrespondenceRecords.Add(item);
  db.ActivityLogs.Add(new PortalActivityLog { UserId=UserId, ActionKey="correspondence.registered", Description="Correspondence registered", EntityType=nameof(CorrespondenceRecord), EntityId=item.TrackingNumber, OccurredAt=now });
  await db.SaveChangesAsync(); TempData["Notice"]=$"مکاتبه با شماره {item.TrackingNumber} ثبت شد."; return RedirectToPage();
 }
}