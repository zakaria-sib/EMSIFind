using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EmsiFind.Areas.Identity.Pages.Account;

public class AccessDeniedModel : PageModel
{
    public void OnGet()
    {
        // Forbid() redirects here: answer with a real 403 status, not 200.
        Response.StatusCode = StatusCodes.Status403Forbidden;
    }
}
