using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
namespace SabaWorkPortal.Pages.UMIMOM;
[Authorize]
public sealed class IndexModel : PageModel { public void OnGet() { } }