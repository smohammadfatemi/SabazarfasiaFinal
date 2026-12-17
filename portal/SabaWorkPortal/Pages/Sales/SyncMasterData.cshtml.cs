using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Sales;

[Authorize]
public sealed class SyncMasterDataModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    public string SnapshotLabel { get; private set; } = "نسخه منتقل‌شده فروش در دسترس نیست.";
    public int SourceCustomers { get; private set; }
    public int SourceProducts { get; private set; }
    public string? Message { get; private set; }
    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanManageRolePermissionsAsync(User, ct)) return Forbid();
        await LoadSourceCountsAsync(ct);
        Message = TempData["SalesMasterSyncMessage"] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostSyncAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanManageRolePermissionsAsync(User, ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return Forbid();

        var batch = await db.FinanceTadbirImportBatches.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.SourceSystem == "Tadbir-Sales-Snapshot" && x.Status == "Completed")
            .OrderByDescending(x => x.ImportedAtUtc)
            .Select(x => new { x.Id, x.ImportedAtUtc })
            .FirstOrDefaultAsync(ct);
        if (batch is null)
        {
            Error = "نسخه آرشیوی فروش تدبیر هنوز تکمیل نشده است.";
            await LoadSourceCountsAsync(ct);
            return Page();
        }

        var customerPayloads = await db.FinanceTadbirImportRows.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.BatchId == batch.Id && x.SourceTable == "__Customer__" && x.SourceFiscalPeriodId == 21)
            .Select(x => x.PayloadJson).ToListAsync(ct);
        var productPayloads = await db.FinanceTadbirImportRows.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.BatchId == batch.Id && x.SourceTable == "__Merchandise__" && x.SourceFiscalPeriodId == 21)
            .Select(x => x.PayloadJson).ToListAsync(ct);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var customers = await db.CrmCustomers.Where(x => x.CompanyId == companyId).ToListAsync(ct);
        var customerByMarker = customers
            .Where(x => TryGetCustomerMarker(x.Notes) is not null)
            .GroupBy(x => TryGetCustomerMarker(x.Notes)!)
            .ToDictionary(x => x.Key, x => x.First(), StringComparer.Ordinal);
        var customerNameSet = customers.Select(x => Normalize(x.Name)).ToHashSet(StringComparer.Ordinal);
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system:sales-master-import";
        var customerAdded = 0;
        var customerUpdated = 0;
        var customerSkipped = 0;

        foreach (var payload in customerPayloads)
        {
            if (!TryParse(payload, out var row)) { customerSkipped++; continue; }
            var sourceId = GetString(row, "Id");
            var name = GetString(row, "Name");
            if (string.IsNullOrWhiteSpace(sourceId) || string.IsNullOrWhiteSpace(name)) { customerSkipped++; continue; }
            var marker = $"[TADBIR:ASABACOLL:CUSTOMER:{sourceId}:FP:21]";
            var address = string.Join("، ", new[] { GetString(row, "Address"), GetString(row, "City"), GetString(row, "Province") }.Where(x => !string.IsNullOrWhiteSpace(x)));
            var phone = GetString(row, "MobileNo") ?? GetString(row, "PhoneNo") ?? "";
            var email = GetString(row, "Email") ?? "";
            if (customerByMarker.TryGetValue(marker, out var existing))
            {
                existing.Name = name.Trim();
                existing.Organization = GetString(row, "Organization") ?? "";
                existing.Phone = phone;
                existing.Email = email;
                existing.Status = ReadBool(row, "Active") ? CrmCustomerStatus.Active : CrmCustomerStatus.Inactive;
                existing.UpdatedAt = DateTime.UtcNow;
                customerUpdated++;
                continue;
            }

            if (customerNameSet.Contains(Normalize(name)))
            {
                customerSkipped++;
                continue;
            }

            var customer = new CrmCustomer
            {
                CompanyId = companyId,
                Name = name.Trim(),
                Organization = GetString(row, "Organization") ?? "",
                Phone = phone,
                Email = email,
                OwnerUserId = userId,
                Status = ReadBool(row, "Active") ? CrmCustomerStatus.Active : CrmCustomerStatus.Inactive,
                Notes = marker + (string.IsNullOrWhiteSpace(address) ? "" : Environment.NewLine + "نشانی مبدأ: " + address),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            db.CrmCustomers.Add(customer);
            customerNameSet.Add(Normalize(name));
            customerByMarker[marker] = customer;
            customerAdded++;
        }

        var inventory = await db.InventoryItems.Where(x => x.CompanyId == companyId).ToListAsync(ct);
        var inventoryBySku = inventory.ToDictionary(x => x.Sku, StringComparer.OrdinalIgnoreCase);
        var skuSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var productAdded = 0;
        var productUpdated = 0;
        var productSkipped = 0;

        foreach (var payload in productPayloads)
        {
            if (!TryParse(payload, out var row)) { productSkipped++; continue; }
            var code = GetString(row, "Code") ?? "";
            var name = GetString(row, "Name");
            if (string.IsNullOrWhiteSpace(name)) { productSkipped++; continue; }
            var sku = string.IsNullOrWhiteSpace(code) ? "TDB-" + GetString(row, "Id") : code.Trim();
            if (!skuSeen.Add(sku)) { productSkipped++; continue; }
            var unit = GetString(row, "UnitId") ?? GetString(row, "Unit") ?? "عدد";
            if (inventoryBySku.TryGetValue(sku, out var existing))
            {
                existing.Name = name.Trim();
                existing.Unit = unit;
                existing.IsActive = ReadBool(row, "Active", defaultValue: true);
                productUpdated++;
                continue;
            }

            var item = new InventoryItem
            {
                CompanyId = companyId,
                Sku = sku,
                Name = name.Trim(),
                Unit = unit,
                ReorderPoint = 0,
                IsActive = ReadBool(row, "Active", defaultValue: true),
                CreatedAtUtc = DateTime.UtcNow
            };
            db.InventoryItems.Add(item);
            inventoryBySku[sku] = item;
            productAdded++;
        }

        await db.SaveChangesAsync(ct);
        db.ActivityLogs.Add(new PortalActivityLog
        {
            CompanyId = companyId,
            UserId = userId,
            ActionKey = "sales.tadbir_master_data_synced",
            Description = $"انتقال اطلاعات پایه فروش تدبیر؛ مشتری جدید: {customerAdded}، اصلاح مشتری: {customerUpdated}، کالای جدید: {productAdded}، اصلاح کالا: {productUpdated}، رد/تعارض: {customerSkipped + productSkipped}.",
            EntityType = "TadbirSalesSnapshot",
            EntityId = batch.Id.ToString(CultureInfo.InvariantCulture),
            OccurredAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        TempData["SalesMasterSyncMessage"] = $"انتقال اطلاعات پایه پایان یافت. مشتری جدید: {customerAdded}، به‌روزرسانی مشتری: {customerUpdated}، کالای جدید: {productAdded}، به‌روزرسانی کالا: {productUpdated}، رکوردهای ردشده/دارای تعارض: {customerSkipped + productSkipped}.";
        return RedirectToPage();
    }

    private async Task LoadSourceCountsAsync(CancellationToken ct)
    {
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return;
        var batch = await db.FinanceTadbirImportBatches.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.SourceSystem == "Tadbir-Sales-Snapshot" && x.Status == "Completed")
            .OrderByDescending(x => x.ImportedAtUtc)
            .Select(x => new { x.Id, x.ImportedAtUtc })
            .FirstOrDefaultAsync(ct);
        if (batch is null) return;
        SourceCustomers = await db.FinanceTadbirImportRows.CountAsync(x => x.BatchId == batch.Id && x.SourceTable == "__Customer__" && x.SourceFiscalPeriodId == 21, ct);
        SourceProducts = await db.FinanceTadbirImportRows.CountAsync(x => x.BatchId == batch.Id && x.SourceTable == "__Merchandise__" && x.SourceFiscalPeriodId == 21, ct);
        var pc = new PersianCalendar();
        SnapshotLabel = $"نسخه آرشیوی تدبیر · {pc.GetYear(batch.ImportedAtUtc):0000}/{pc.GetMonth(batch.ImportedAtUtc):00}/{pc.GetDayOfMonth(batch.ImportedAtUtc):00}";
    }

    private static bool TryParse(string json, out JsonElement root)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            root = doc.RootElement.Clone();
            return true;
        }
        catch (JsonException) { root = default; return false; }
    }

    private static string? GetString(JsonElement root, string key) =>
        root.TryGetProperty(key, out var value) && value.ValueKind != JsonValueKind.Null ? value.ToString() : null;

    private static bool ReadBool(JsonElement root, string key, bool defaultValue = false)
    {
        if (!root.TryGetProperty(key, out var value)) return defaultValue;
        if (value.ValueKind == JsonValueKind.True) return true;
        if (value.ValueKind == JsonValueKind.False) return false;
        if (int.TryParse(value.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)) return number != 0;
        return bool.TryParse(value.ToString(), out var parsed) ? parsed : defaultValue;
    }

    private static string? TryGetCustomerMarker(string notes)
    {
        if (string.IsNullOrWhiteSpace(notes) || !notes.StartsWith("[TADBIR:ASABACOLL:CUSTOMER:", StringComparison.Ordinal)) return null;
        var end = notes.IndexOf(']');
        return end > 0 ? notes[..(end + 1)] : null;
    }

    private static string Normalize(string value) => string.Join(' ', value.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
}
