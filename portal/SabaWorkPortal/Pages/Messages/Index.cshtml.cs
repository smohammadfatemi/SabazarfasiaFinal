using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Messages;

[Authorize]
public class IndexModel(PortalDbContext db, IWebHostEnvironment env) : PageModel
{
    private const long MaxFileBytes = 8 * 1024 * 1024;
    private const long MaxMessageFilesBytes = 16 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase) { ".pdf", ".png", ".jpg", ".jpeg", ".txt", ".csv" };
    public List<ContactRow> Contacts { get; private set; } = [];
    public List<MessageRow> Messages { get; private set; } = [];
    public string CurrentUserId { get; private set; } = "";
    public string SelectedContactId { get; private set; } = "";
    public string? ContactSearch { get; private set; }
    public string? MessageSearch { get; private set; }
    public int UnreadTotal { get; private set; }
    public string? Error { get; private set; }
    public sealed record ContactRow(string Id, string Name, string Department, int UnreadCount);
    public sealed record AttachmentRow(int Id, string Name, long SizeBytes);
    public sealed record MessageRow(int Id, string SenderId, string SenderName, string Body, DateTime SentAt, DateTime? ReadAt, List<AttachmentRow> Files);

    public async Task<IActionResult> OnGetAsync(string? contact, string? error, string? contactSearch, string? messageSearch)
    {
        CurrentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        ContactSearch = (contactSearch ?? "").Trim();
        if (ContactSearch.Length > 60) ContactSearch = ContactSearch[..60];
        MessageSearch = (messageSearch ?? "").Trim();
        if (MessageSearch.Length > 100) MessageSearch = MessageSearch[..100];
        Error = error switch { "badfile" => "فایل انتخاب‌شده با محتوای واقعی آن مطابقت ندارد.", "invalid" => "اطلاعات پیام یا فایل معتبر نیست؛ محدودیت‌ها را بررسی کنید.", _ => null };
        if (string.IsNullOrWhiteSpace(CurrentUserId)) return Challenge();
        var companyId = db.CurrentCompanyId;
        if (companyId is null) return Forbid();
        var currentUserIsActiveMember = await db.CompanyMemberships.AsNoTracking()
            .AnyAsync(m => m.CompanyId == companyId && m.UserId == CurrentUserId && m.IsActive);
        if (!currentUserIsActiveMember) return Forbid();

        var memberIds = await db.CompanyMemberships.AsNoTracking()
            .Where(m => m.CompanyId == companyId && m.IsActive && m.UserId != CurrentUserId)
            .Select(m => m.UserId).Distinct().ToListAsync();

        var people = await db.Users.AsNoTracking().Where(u => memberIds.Contains(u.Id))
            .Select(u => new { u.Id, u.DisplayName, u.Department }).ToListAsync();
        var unreadBySender = await db.DirectMessages.AsNoTracking()
            .Where(m => m.CompanyId == companyId && m.RecipientId == CurrentUserId && m.ReadAt == null)
            .GroupBy(m => m.SenderId)
            .Select(g => new { SenderId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.SenderId, x => x.Count);
        UnreadTotal = unreadBySender.Values.Sum();

        Contacts = people
            .Select(p => new ContactRow(p.Id, string.IsNullOrWhiteSpace(p.DisplayName) ? "کاربر" : p.DisplayName,
                p.Department ?? "", unreadBySender.GetValueOrDefault(p.Id, 0)))
            .Where(p => string.IsNullOrWhiteSpace(ContactSearch)
                || p.Name.Contains(ContactSearch, StringComparison.OrdinalIgnoreCase)
                || p.Department.Contains(ContactSearch, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(p => p.UnreadCount)
            .ThenBy(p => p.Name)
            .ToList();

        if (contact is not null && memberIds.Contains(contact))
            SelectedContactId = contact;
        if (!string.IsNullOrEmpty(SelectedContactId))
        {
            var thread = db.DirectMessages.AsNoTracking()
                .Where(m => m.CompanyId == companyId &&
                    ((m.SenderId == CurrentUserId && m.RecipientId == SelectedContactId) ||
                     (m.SenderId == SelectedContactId && m.RecipientId == CurrentUserId)))
                .Where(m => string.IsNullOrEmpty(MessageSearch) || m.Body.Contains(MessageSearch))
                .OrderByDescending(m => m.SentAt).ThenByDescending(m => m.Id).Take(250);
            var rows = await thread.Select(m => new { m.Id, m.SenderId, m.Body, m.SentAt, m.ReadAt,
                Files = m.Attachments.Select(a => new AttachmentRow(a.Id, a.OriginalName, a.SizeBytes)).ToList() }).ToListAsync();
            var senderIds = rows.Select(m => m.SenderId).Distinct().ToList();
            var senderNames = await db.Users.AsNoTracking().Where(u => senderIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.DisplayName);
            foreach (var m in rows)
            {
                Messages.Add(new MessageRow(m.Id, m.SenderId,
                    senderNames.GetValueOrDefault(m.SenderId, "کاربر"), m.Body, m.SentAt, m.ReadAt, m.Files));
            }
            Messages.Reverse(); // Show the most recent 250 messages in chronological order.
            var unread = await db.DirectMessages.Where(m => m.CompanyId == companyId && m.SenderId == SelectedContactId && m.RecipientId == CurrentUserId && m.ReadAt == null).ToListAsync();
            foreach (var message in unread) message.ReadAt = DateTime.UtcNow;
            if (unread.Count > 0) await db.SaveChangesAsync();
        }
        return Page();
    }

    public async Task<IActionResult> OnPostSendAsync(string contactId, string body, List<IFormFile>? files)
    {
        var senderId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (string.IsNullOrWhiteSpace(senderId)) return Challenge();
        if (companyId is null) return Forbid();
        var senderIsActiveMember = await db.CompanyMemberships.AsNoTracking()
            .AnyAsync(m => m.CompanyId == companyId && m.UserId == senderId && m.IsActive);
        var recipientIsActiveMember = await db.CompanyMemberships.AsNoTracking()
            .AnyAsync(m => m.CompanyId == companyId && m.UserId == contactId && m.IsActive);
        if (!senderIsActiveMember || !recipientIsActiveMember || contactId == senderId) return Forbid();
        body = (body ?? "").Trim();
        files ??= [];
        if (body.Length > 4000) ModelState.AddModelError(nameof(body), "متن پیام حداکثر ۴۰۰۰ نویسه باشد.");
        if (files.Count > 3) ModelState.AddModelError(string.Empty, "حداکثر ۳ فایل در هر پیام مجاز است.");
        if (files.Sum(file => file.Length) > MaxMessageFilesBytes)
            ModelState.AddModelError(string.Empty, "مجموع حجم فایل‌های هر پیام نباید بیشتر از ۱۶ مگابایت باشد.");
        if (string.IsNullOrWhiteSpace(body) && files.Count == 0) ModelState.AddModelError(string.Empty, "پیام یا فایل انتخاب کنید.");
        foreach (var file in files)
        {
            if (file.Length == 0 || file.Length > MaxFileBytes || !AllowedExtensions.Contains(Path.GetExtension(file.FileName)))
                ModelState.AddModelError(string.Empty, "فایل نامعتبر یا بزرگ‌تر از ۸ مگابایت است. PDF، PNG، JPG، TXT و CSV مجاز هستند");
        }
        if (!ModelState.IsValid)
        {
            Error = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).Distinct());
            return RedirectToPage(new { contact = contactId, error = "invalid" });
        }

        var msg = new PortalDirectMessage { SenderId = senderId, RecipientId = contactId, Body = body, SentAt = DateTime.UtcNow };
        foreach (var file in files)
        {
            if (!await VerifyFileSignatureAsync(file))
            {
                return RedirectToPage(new { contact = contactId, error = "badfile" });
            }
        }
        var root = Path.Combine(env.ContentRootPath, "App_Data", "MessageFiles");
        var createdFiles = new List<string>();
        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            db.DirectMessages.Add(msg);
            await db.SaveChangesAsync();
            if (files.Count > 0)
            {
                Directory.CreateDirectory(root);
                foreach (var file in files)
                {
                    var stored = Guid.NewGuid().ToString("N") + Path.GetExtension(file.FileName).ToLowerInvariant();
                    var full = Path.Combine(root, stored);
                    await using (var stream = System.IO.File.Create(full))
                        await file.CopyToAsync(stream);
                    createdFiles.Add(full);
                    db.MessageAttachments.Add(new PortalMessageAttachment {
                        MessageId = msg.Id, StoredName = stored, OriginalName = Path.GetFileName(file.FileName),
                        ContentType = SafeContentType(Path.GetExtension(file.FileName)), SizeBytes = file.Length
                    });
                }
            }
            db.ActivityLogs.Add(new PortalActivityLog { UserId = senderId, ActionKey = "message.sent", Description = "پیام خصوصی ارسال شد.", EntityType = "DirectMessage", EntityId = msg.Id.ToString(), OccurredAt = DateTime.UtcNow });
            db.Notifications.Add(new PortalNotification {
                UserId = contactId, Title = "پیام جدید", Message = "یک پیام جدید برای شما ارسال شده است.",
                Link = "/Messages?contact=" + Uri.EscapeDataString(senderId), CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            foreach (var createdFile in createdFiles)
            {
                try { if (System.IO.File.Exists(createdFile)) System.IO.File.Delete(createdFile); }
                catch { /* Cleanup is best-effort; never mask the original failure. */ }
            }
            throw;
        }
        return RedirectToPage(new { contact = contactId });
    }

    public async Task<IActionResult> OnGetDownloadAsync(int id)
    {
        var uid = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(uid)) return Challenge();
        var companyId = db.CurrentCompanyId;
        if (companyId is null) return Forbid();

        var callerIsActiveMember = await db.CompanyMemberships.AsNoTracking()
            .AnyAsync(m => m.CompanyId == companyId && m.UserId == uid && m.IsActive);
        if (!callerIsActiveMember) return Forbid();

        var attachment = await db.MessageAttachments
            .Where(a => a.CompanyId == companyId && a.Message != null && a.Message.CompanyId == companyId)
            .Include(a => a.Message)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (attachment?.Message is null || (attachment.Message.SenderId != uid && attachment.Message.RecipientId != uid))
            return NotFound();
        var allowedExt = AllowedExtensions.Contains(Path.GetExtension(attachment.StoredName));
        var storedBase = Path.GetFileName(attachment.StoredName);
        if (!allowedExt || !string.Equals(storedBase, attachment.StoredName, StringComparison.Ordinal)) return NotFound();
        var root = Path.GetFullPath(Path.Combine(env.ContentRootPath, "App_Data", "MessageFiles"));
        var path = Path.GetFullPath(Path.Combine(root, storedBase));
        if (!path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal) || !System.IO.File.Exists(path)) return NotFound();
        Response.Headers["Cache-Control"] = "private, no-store";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return PhysicalFile(path, attachment.ContentType, Path.GetFileName(attachment.OriginalName));
    }

    private static string SafeContentType(string ext) => ext.ToLowerInvariant() switch
    {
        ".pdf" => "application/pdf", ".png" => "image/png", ".jpg" or ".jpeg" => "image/jpeg",
        ".txt" => "text/plain", ".csv" => "text/csv", _ => "application/octet-stream"
    };

    private static async Task<bool> VerifyFileSignatureAsync(IFormFile file)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var bytes = new byte[8];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(bytes.AsMemory(0, bytes.Length));
        if (ext == ".pdf") return read >= 5 && bytes.AsSpan(0,5).SequenceEqual("%PDF-"u8);
        if (ext == ".png") return read >= 8 && bytes.AsSpan(0,8).SequenceEqual(new byte[] {137,80,78,71,13,10,26,10});
        if (ext is ".jpg" or ".jpeg") return read >= 3 && bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255;
        if (ext is ".txt" or ".csv")
        {
            if (file.Length == 0 || read == 0 || bytes.AsSpan(0,read).Contains((byte)0)) return false;
            try
            {
                await using var contentStream = file.OpenReadStream();
                using var buffer = new MemoryStream();
                await contentStream.CopyToAsync(buffer);
                var content = buffer.ToArray();
                if (content.AsSpan().Contains((byte)0)) return false;
                _ = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetString(content);
                return true;
            }
            catch (DecoderFallbackException) { return false; }
        }
        return false;
    }
}