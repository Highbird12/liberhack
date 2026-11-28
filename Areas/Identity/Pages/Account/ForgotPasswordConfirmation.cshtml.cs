using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BookLibrary.Areas.Identity.Pages.Account;

// Replaces the built-in page of the same name so it can be shown in Bulgarian and English.
[AllowAnonymous]
public class ForgotPasswordConfirmationModel : PageModel
{
    public void OnGet() { }
}
