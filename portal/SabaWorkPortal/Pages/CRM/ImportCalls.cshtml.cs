using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.CRM;

[Authorize]
[RequestSizeLimit(10 * 1024 * 1024)]
public sealed class ImportCallsModel(IssabelCdrCsvParser parser, SabaWorkPortal.Services.ICompanyScope companyScope) : PageModel
{
    [BindProperty] public IFormFile? CsvFile { get; set; }
    public IssabelCdrCsvParser.ParseResult? Preview { get; private set; }
    public string? Error { get; private set; }

    public IActionResult OnGet()
    {
        if (companyScope.CompanyId is null) return Forbid();
        return Page();
    }

    public async Task<IActionResult> OnPostPreviewAsync(CancellationToken cancellationToken)
    {
        if (companyScope.CompanyId is null) return Forbid();
        if (CsvFile is null || CsvFile.Length == 0 || !Path.GetExtension(CsvFile.FileName).Equals(".csv", StringComparison.OrdinalIgnoreCase))
        {
            Error = "یک فایل CSV معتبر انتخاب کنید.";
            return Page();
        }
        if (CsvFile.Length > 10 * 1024 * 1024)
        {
            Error = "حداکثر حجم فایل ۱۰ مگابایت است.";
            return Page();
        }

        await using var stream = new MemoryStream();
        await CsvFile.CopyToAsync(stream, cancellationToken);
        try
        {
            Preview = parser.Parse(stream.ToArray());
        }
        catch (InvalidDataException ex)
        {
            Error = ex.Message;
        }
        return Page();
    }
}
