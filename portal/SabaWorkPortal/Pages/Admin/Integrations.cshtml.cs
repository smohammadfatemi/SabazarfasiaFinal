using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Admin;

[Authorize]
public sealed class IntegrationsModel(
    PortalDbContext db,
    CompanyIntegrationSecretProtector secrets,
    CompanyIntegrationConnectionTester tester) : PageModel
{
    public sealed class ConnectionInput
    {
        public int Id { get; set; }

        [Required, StringLength(120, MinimumLength = 2)]
        public string Name { get; set; } = "";

        public CompanyIntegrationKind Kind { get; set; } = CompanyIntegrationKind.ActiveDirectory;

        [Required, StringLength(255)]
        public string Host { get; set; } = "DC.saba.local";

        [Range(1, 65535)]
        public int Port { get; set; } = 389;

        public bool UseTls { get; set; } = true;

        [StringLength(512)]
        public string? BaseDistinguishedName { get; set; }

        [StringLength(255)]
        public string? UserPrincipalSuffix { get; set; }

        [StringLength(1200)]
        public string? EndpointUrl { get; set; }

        public CompanyIntegrationAuthMode AuthMode { get; set; } = CompanyIntegrationAuthMode.UserCredentials;

        [StringLength(2000)]
        public string? Secret { get; set; }

        public bool IsEnabled { get; set; }
    }

    public sealed record ConnectionRow(
        int Id,
        string Name,
        CompanyIntegrationKind Kind,
        string Host,
        int Port,
        bool UseTls,
        bool IsEnabled,
        bool SecretConfigured,
        DateTime? LastTestedAtUtc,
        bool? LastTestSucceeded,
        string? LastTestSummary)
    {
        public string KindLabel => Kind switch
        {
            CompanyIntegrationKind.ActiveDirectory => "Active Directory",
            CompanyIntegrationKind.RestApi => "REST API",
            CompanyIntegrationKind.SoapApi => "SOAP API",
            CompanyIntegrationKind.SqlServerReadOnly => "تدبیر / SQL Server فقط‌خواندنی",
            _ => "Unknown"
        };
    }

    [BindProperty] public ConnectionInput Input { get; set; } = new();
    public IReadOnlyList<ConnectionRow> Connections { get; private set; } = [];
    public string? Notice { get; private set; }
    public string? ErrorMessage { get; private set; }

    private int? CompanyId => db.CurrentCompanyId;
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    private async Task<bool> IsCompanyAdminAsync(CancellationToken cancellationToken)
    {
        if (User.IsInRole("SuperAdmin"))
            return CompanyId is not null;

        if (CompanyId is null || string.IsNullOrWhiteSpace(UserId))
            return false;

        var role = await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId.Value && x.UserId == UserId && x.IsActive)
            .Select(x => x.Role)
            .FirstOrDefaultAsync(cancellationToken);

        return role == "CompanyAdmin";
    }

    private async Task LoadConnectionsAsync(CancellationToken cancellationToken)
    {
        if (CompanyId is null)
            return;

        Connections = await db.CompanyIntegrationConnections.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId.Value)
            .OrderBy(x => x.Kind).ThenBy(x => x.Name)
            .Select(x => new ConnectionRow(
                x.Id, x.Name, x.Kind, x.Host, x.Port, x.UseTls, x.IsEnabled,
                x.ProtectedSecret != null && x.ProtectedSecret != "",
                x.LastTestedAtUtc, x.LastTestSucceeded, x.LastTestSummary))
            .ToListAsync(cancellationToken);
    }

    private async Task EnsureTadbirBridgeConnectionAsync(CancellationToken cancellationToken)
    {
        if (!User.IsInRole("SuperAdmin") || CompanyId is not int companyId)
            return;

        var apiKey = Environment.GetEnvironmentVariable("TADBIR_BRIDGE_API_KEY");
        if (string.IsNullOrWhiteSpace(apiKey) || apiKey.Length < 32)
            return;

        const string host = "192.168.10.18";
        const string endpoint = "http://192.168.10.18:8085/health";
        var connection = await db.CompanyIntegrationConnections
            .SingleOrDefaultAsync(x => x.CompanyId == companyId
                && x.Kind == CompanyIntegrationKind.RestApi
                && x.Host == host && x.Port == 8085, cancellationToken);

        var isNew = connection is null;
        connection ??= new CompanyIntegrationConnection
        {
            CompanyId = companyId,
            CreatedByUserId = UserId,
            CreatedAtUtc = DateTime.UtcNow
        };

        // Avoid re-encrypting the key, re-testing the bridge, and writing to SQL on
        // every page refresh. Reconcile only when configuration or test state changes.
        var storedKey = secrets.TryUnprotect(connection.ProtectedSecret);
        var configurationChanged = isNew
            || connection.Name != "وب‌سرویس زنده فروش تدبیر"
            || connection.EndpointUrl != endpoint
            || connection.AuthMode != CompanyIntegrationAuthMode.Bearer
            || !string.Equals(storedKey, apiKey, StringComparison.Ordinal);
        var needsTest = configurationChanged
            || !connection.IsEnabled
            || connection.LastTestSucceeded != true;

        if (!needsTest)
            return;

        connection.Name = "وب‌سرویس زنده فروش تدبیر";
        connection.Kind = CompanyIntegrationKind.RestApi;
        connection.Host = host;
        connection.Port = 8085;
        connection.UseTls = false;
        connection.EndpointUrl = endpoint;
        connection.AuthMode = CompanyIntegrationAuthMode.Bearer;
        if (configurationChanged)
            connection.ProtectedSecret = secrets.Protect(apiKey);
        connection.BaseDistinguishedName = null;
        connection.UserPrincipalSuffix = null;
        connection.UpdatedAtUtc = DateTime.UtcNow;

        var result = await tester.TestAsync(connection, apiKey, cancellationToken);
        connection.LastTestedAtUtc = DateTime.UtcNow;
        connection.LastTestSucceeded = result.Succeeded;
        connection.LastTestSummary = result.Summary;
        connection.IsEnabled = result.Succeeded;

        if (isNew)
            db.CompanyIntegrationConnections.Add(connection);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IActionResult> OnGetAsync(int? editId, CancellationToken cancellationToken)
    {
        if (!await IsCompanyAdminAsync(cancellationToken))
            return Forbid();

        if (editId is not null && CompanyId is not null)
        {
            var existing = await db.CompanyIntegrationConnections.AsNoTracking()
                .SingleOrDefaultAsync(x => x.CompanyId == CompanyId.Value && x.Id == editId.Value, cancellationToken);
            if (existing is not null)
            {
                Input = new ConnectionInput
                {
                    Id = existing.Id,
                    Name = existing.Name,
                    Kind = existing.Kind,
                    Host = existing.Host,
                    Port = existing.Port,
                    UseTls = existing.UseTls,
                    BaseDistinguishedName = existing.BaseDistinguishedName,
                    UserPrincipalSuffix = existing.UserPrincipalSuffix,
                    EndpointUrl = existing.EndpointUrl,
                    AuthMode = existing.AuthMode,
                    IsEnabled = existing.IsEnabled
                };
            }
        }

        await EnsureTadbirBridgeConnectionAsync(cancellationToken);
        await LoadConnectionsAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        if (!await IsCompanyAdminAsync(cancellationToken))
            return Forbid();
        if (CompanyId is null)
            return Forbid();

        if (!Enum.IsDefined(Input.Kind))
            ModelState.AddModelError("Input.Kind", "نوع اتصال معتبر نیست.");
        if (!Enum.IsDefined(Input.AuthMode))
            ModelState.AddModelError("Input.AuthMode", "روش احراز هویت معتبر نیست.");
        if (Input.Kind == CompanyIntegrationKind.ActiveDirectory)
        {
            if (!Uri.CheckHostName(Input.Host.Trim()).Equals(UriHostNameType.Dns)
                && !System.Net.IPAddress.TryParse(Input.Host.Trim(), out _))
                ModelState.AddModelError("Input.Host", "نام میزبان یا IP معتبر نیست.");
            if (Input.IsEnabled && string.IsNullOrWhiteSpace(Input.BaseDistinguishedName))
                ModelState.AddModelError("Input.BaseDistinguishedName", "برای فعال‌سازی ورود دامین، Base DN باید تکمیل شود.");
            if (Input.IsEnabled && !string.IsNullOrWhiteSpace(Input.UserPrincipalSuffix))
            {
                var suffix = Input.UserPrincipalSuffix.Trim().TrimStart('@');
                if (suffix.Contains('@') || Uri.CheckHostName(suffix) != UriHostNameType.Dns)
                    ModelState.AddModelError("Input.UserPrincipalSuffix", "پسوند UPN باید یک نام دامنه معتبر مانند saba.local باشد.");
            }            if (Input.IsEnabled && string.IsNullOrWhiteSpace(Input.UserPrincipalSuffix))
                ModelState.AddModelError("Input.UserPrincipalSuffix", "برای مسیریابی امن چندشرکتی، پسوند UPN باید مشخص شود.");
            if (!Input.UseTls || Input.Port is not (389 or 636))
                ModelState.AddModelError("Input.Port", "برای Active Directory فقط 389 با StartTLS یا 636 با LDAPS مجاز است.");
        }
        else if (Input.Kind == CompanyIntegrationKind.SqlServerReadOnly)
        {
            if (!Uri.CheckHostName(Input.Host.Trim()).Equals(UriHostNameType.Dns)
                && !System.Net.IPAddress.TryParse(Input.Host.Trim(), out _))
                ModelState.AddModelError("Input.Host", "نام میزبان یا IP سرور SQL معتبر نیست.");
            if (!Input.UseTls)
                ModelState.AddModelError("Input.UseTls", "اتصال تدبیر بدون رمزنگاری TLS مجاز نیست.");
            if (Input.AuthMode is not (CompanyIntegrationAuthMode.UserCredentials or CompanyIntegrationAuthMode.Basic))
                ModelState.AddModelError("Input.AuthMode", "برای SQL Server فقط Windows Integrated یا SQL Login مجاز است.");
            Input.EndpointUrl = null;
            Input.BaseDistinguishedName = null;
            Input.UserPrincipalSuffix = null;
            if (Input.AuthMode == CompanyIntegrationAuthMode.Basic && string.IsNullOrWhiteSpace(Input.Secret) && Input.Id == 0)
                ModelState.AddModelError("Input.Secret", "برای SQL Login نام کاربری و گذرواژه را به‌شکل username:password وارد کنید.");
        }
        else
        {
            if (!Uri.TryCreate(Input.EndpointUrl, UriKind.Absolute, out var endpoint)
                || !string.IsNullOrEmpty(endpoint.UserInfo))
                ModelState.AddModelError("Input.EndpointUrl", "نشانی وب‌سرویس معتبر نیست و اطلاعات ورود نباید داخل URL قرار گیرد.");
            else
            {
                var temporaryTadbirHttp = endpoint.Scheme == Uri.UriSchemeHttp
                    && endpoint.Host == "192.168.10.18" && endpoint.Port == 8085
                    && endpoint.AbsolutePath == "/health" && string.IsNullOrEmpty(endpoint.Query);
                if (endpoint.Scheme != Uri.UriSchemeHttps && !temporaryTadbirHttp)
                    ModelState.AddModelError("Input.EndpointUrl", "HTTP فقط برای وب‌سرویس موقت تدبیر در 192.168.10.18:8085 مجاز است؛ سایر وب‌سرویس‌ها باید HTTPS باشند.");
                if (temporaryTadbirHttp && Input.AuthMode != CompanyIntegrationAuthMode.Bearer)
                    ModelState.AddModelError("Input.AuthMode", "برای اتصال موقت تدبیر فقط احراز هویت Bearer مجاز است.");
                Input.Host = endpoint.DnsSafeHost;
                Input.Port = endpoint.IsDefaultPort ? 80 : endpoint.Port;
                Input.UseTls = endpoint.Scheme == Uri.UriSchemeHttps;
            }

            if (Input.AuthMode == CompanyIntegrationAuthMode.UserCredentials)
                ModelState.AddModelError("Input.AuthMode", "برای وب‌سرویس از None، Basic یا Bearer استفاده کنید.");
            if (Input.AuthMode is CompanyIntegrationAuthMode.Basic or CompanyIntegrationAuthMode.Bearer
                && string.IsNullOrWhiteSpace(Input.Secret)
                && Input.Id == 0)
                ModelState.AddModelError("Input.Secret", "برای این روش احراز هویت باید اعتبارنامه وارد شود.");
        }

        if (!ModelState.IsValid)
        {
            ErrorMessage = "اطلاعات اتصال را بررسی کنید.";
            await LoadConnectionsAsync(cancellationToken);
            return Page();
        }

        CompanyIntegrationConnection? entity = null;
        if (Input.Id > 0)
        {
            entity = await db.CompanyIntegrationConnections
                .SingleOrDefaultAsync(x => x.CompanyId == CompanyId.Value && x.Id == Input.Id, cancellationToken);
            if (entity is null)
                return NotFound();
        }

        entity ??= new CompanyIntegrationConnection
        {
            CompanyId = CompanyId.Value,
            CreatedByUserId = UserId,
            CreatedAtUtc = DateTime.UtcNow
        };

        var authModeChanged = entity.Kind != Input.Kind || entity.AuthMode !=
            (Input.Kind == CompanyIntegrationKind.ActiveDirectory ? CompanyIntegrationAuthMode.UserCredentials : Input.AuthMode);
        if (Input.Kind != CompanyIntegrationKind.ActiveDirectory
            && Input.AuthMode is CompanyIntegrationAuthMode.Basic or CompanyIntegrationAuthMode.Bearer
            && string.IsNullOrWhiteSpace(Input.Secret)
            && (string.IsNullOrWhiteSpace(entity.ProtectedSecret) || secrets.TryUnprotect(entity.ProtectedSecret) is null || authModeChanged))
        {
            ModelState.AddModelError("Input.Secret", "با تغییر روش احراز هویت، اعتبارنامه جدید لازم است.");
            ErrorMessage = "اعتبارنامه وب‌سرویس را وارد کنید.";
            await LoadConnectionsAsync(cancellationToken);
            return Page();
        }
        var effectiveAuthMode = Input.Kind == CompanyIntegrationKind.ActiveDirectory
            ? CompanyIntegrationAuthMode.UserCredentials : Input.AuthMode;
        var connectionSettingsChanged = entity.Id == 0
            || entity.Kind != Input.Kind
            || !string.Equals(entity.Host, Input.Host.Trim(), StringComparison.OrdinalIgnoreCase)
            || entity.Port != Input.Port
            || entity.UseTls != Input.UseTls
            || !string.Equals(entity.BaseDistinguishedName, Input.BaseDistinguishedName?.Trim(), StringComparison.OrdinalIgnoreCase)
            || !string.Equals(entity.UserPrincipalSuffix, Input.UserPrincipalSuffix?.Trim(), StringComparison.OrdinalIgnoreCase)
            || !string.Equals(entity.EndpointUrl, Input.EndpointUrl?.Trim(), StringComparison.OrdinalIgnoreCase)
            || entity.AuthMode != effectiveAuthMode
            || !string.IsNullOrWhiteSpace(Input.Secret);

        if (Input.IsEnabled && (connectionSettingsChanged
            || entity.LastTestSucceeded != true
            || entity.LastTestedAtUtc is null))
        {
            ModelState.AddModelError("Input.IsEnabled", "برای فعال‌سازی، ابتدا تنظیمات را ذخیره و آزمون اتصال موفق را اجرا کنید.");
            ErrorMessage = "اتصال تا زمان موفقیت آزمون تنظیمات فعال نمی‌شود.";
            await LoadConnectionsAsync(cancellationToken);
            return Page();
        }
        entity.Name = Input.Name.Trim();
        entity.Kind = Input.Kind;
        entity.Host = Input.Host.Trim();
        entity.Port = Input.Port;
        entity.UseTls = Input.UseTls;
        entity.BaseDistinguishedName = string.IsNullOrWhiteSpace(Input.BaseDistinguishedName)
            ? null : Input.BaseDistinguishedName.Trim();
        entity.UserPrincipalSuffix = string.IsNullOrWhiteSpace(Input.UserPrincipalSuffix)
            ? null : Input.UserPrincipalSuffix.Trim();
        entity.EndpointUrl = string.IsNullOrWhiteSpace(Input.EndpointUrl)
            ? null : Input.EndpointUrl.Trim();
        entity.AuthMode = Input.Kind == CompanyIntegrationKind.ActiveDirectory
            ? CompanyIntegrationAuthMode.UserCredentials : Input.AuthMode;
        entity.IsEnabled = Input.IsEnabled;
        if (connectionSettingsChanged)
        {
            entity.LastTestedAtUtc = null;
            entity.LastTestSucceeded = null;
            entity.LastTestSummary = null;
        }
        entity.UpdatedAtUtc = DateTime.UtcNow;

        if (Input.Kind == CompanyIntegrationKind.ActiveDirectory
            || Input.AuthMode == CompanyIntegrationAuthMode.None
            || (Input.Kind == CompanyIntegrationKind.SqlServerReadOnly && Input.AuthMode == CompanyIntegrationAuthMode.UserCredentials))
        {
            entity.ProtectedSecret = null;
        }
        else if (!string.IsNullOrWhiteSpace(Input.Secret))
        {
            entity.ProtectedSecret = secrets.Protect(Input.Secret);
        }

        if (entity.Id == 0)
            db.CompanyIntegrationConnections.Add(entity);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            Notice = "تنظیمات اتصال شرکت ذخیره شد. برای تأیید ارتباط، آزمون اتصال را اجرا کنید.";
        }
        catch (DbUpdateConcurrencyException)
        {
            ModelState.AddModelError(string.Empty, "این اتصال هم‌زمان توسط کاربر دیگری تغییر کرده است. صفحه را تازه‌سازی و دوباره بررسی کنید.");
            ErrorMessage = "تعارض هم‌زمانی؛ تغییرات شما ذخیره نشد.";
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "ذخیره تنظیمات انجام نشد؛ نام اتصال ممکن است تکراری باشد.");
            ErrorMessage = "خطا در ذخیره تنظیمات.";
        }

        Input.Secret = null;
        await LoadConnectionsAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostTestAsync(int id, CancellationToken cancellationToken)
    {
        if (!await IsCompanyAdminAsync(cancellationToken) || CompanyId is null)
            return Forbid();

        var connection = await db.CompanyIntegrationConnections
            .SingleOrDefaultAsync(x => x.CompanyId == CompanyId.Value && x.Id == id, cancellationToken);
        if (connection is null)
            return NotFound();

        var secret = secrets.TryUnprotect(connection.ProtectedSecret);
        var result = await tester.TestAsync(connection, secret, cancellationToken);
        connection.LastTestedAtUtc = DateTime.UtcNow;
        connection.LastTestSucceeded = result.Succeeded;
        connection.LastTestSummary = result.Summary.Length <= 600
            ? result.Summary : result.Summary[..600];
        connection.UpdatedAtUtc = DateTime.UtcNow;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            Notice = null;
            ErrorMessage = "تنظیمات اتصال هنگام آزمون تغییر کرده است؛ صفحه را تازه‌سازی و آزمون را تکرار کنید.";
            await LoadConnectionsAsync(cancellationToken);
            return Page();
        }

        Notice = result.Succeeded ? "آزمون اتصال موفق بود." : null;
        ErrorMessage = result.Succeeded ? null : result.Summary;
        await LoadConnectionsAsync(cancellationToken);
        return Page();
    }
}