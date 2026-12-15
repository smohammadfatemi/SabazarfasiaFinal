using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Reports;

[Authorize]
public sealed class EmployerRequirementsModel(PortalDbContext db, IWebHostEnvironment environment) : PageModel
{
    private static readonly SemaphoreSlim FileGate = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private const int MaxRecords = 5000;

    public sealed record RequirementHistory(string Action, string Details, DateTime AtUtc, string Actor);
    public sealed record RequirementEntry(
        string Id, int CompanyId, string Title, string FullText, string Module, string Priority,
        string AcceptanceCriteria, string Status, DateTime CreatedAtUtc, string CreatedBy,
        IReadOnlyList<RequirementHistory> History);

    public IReadOnlyList<RequirementEntry> Requirements { get; private set; } = [];
    public int TotalCount => Requirements.Count;
    public bool CanManageStatus { get; private set; }
    public string? SuccessMessage { get; private set; }
    public string? ErrorMessage { get; private set; }

    [BindProperty] public string Title { get; set; } = "";
    [BindProperty] public string FullText { get; set; } = "";
    [BindProperty] public string Module { get; set; } = "عمومی";
    [BindProperty] public string Priority { get; set; } = "بالا";
    [BindProperty] public string AcceptanceCriteria { get; set; } = "";
    [BindProperty] public string RequirementId { get; set; } = "";
    [BindProperty] public string NewStatus { get; set; } = "";

    private async Task<bool> IsCompanyMemberAsync(int companyId, string userId, CancellationToken ct) =>
        User.IsInRole("SuperAdmin") || await db.CompanyMemberships.AsNoTracking()
            .AnyAsync(x => x.CompanyId == companyId && x.UserId == userId && x.IsActive, ct);

    private string StorePath(int companyId)
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "SabaWorkPortal", "EmployerRequirements");
        Directory.CreateDirectory(root);
        return Path.Combine(root, $"company-{companyId}.json");
    }

    private async Task<List<RequirementEntry>> ReadAsync(int companyId, CancellationToken ct)
    {
        var path = StorePath(companyId);
        if (!System.IO.File.Exists(path)) return [];
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true);
        return await JsonSerializer.DeserializeAsync<List<RequirementEntry>>(stream, JsonOptions, ct) ?? [];
    }

    private async Task WriteAsync(int companyId, List<RequirementEntry> items, CancellationToken ct)
    {
        var path = StorePath(companyId);
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
                await JsonSerializer.SerializeAsync(stream, items, JsonOptions, ct);
            System.IO.File.Move(temp, path, true);
        }
        finally
        {
            if (System.IO.File.Exists(temp)) System.IO.File.Delete(temp);
        }
    }

    private async Task LoadAsync(int companyId, CancellationToken ct)
    {
        await FileGate.WaitAsync(ct);
        try
        {
            Requirements = (await ReadAsync(companyId, ct))
                .Where(x => x.CompanyId == companyId)
                .OrderByDescending(x => x.CreatedAtUtc).ToList();
        }
        finally { FileGate.Release(); }
    }

    public Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
        => Task.FromResult<IActionResult>(RedirectToPage("/Projects/RequestArchive"));

    public Task<IActionResult> OnPostChangeStatusAsync(CancellationToken cancellationToken)
        => Task.FromResult<IActionResult>(RedirectToPage("/Projects/RequestArchive"));

    public Task<IActionResult> OnPostCreateAsync(CancellationToken cancellationToken)
        => Task.FromResult<IActionResult>(RedirectToPage("/Projects/RequestArchive"));
}
