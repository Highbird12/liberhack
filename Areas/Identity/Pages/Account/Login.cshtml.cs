using System.ComponentModel.DataAnnotations;
using BookLibrary.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BookLibrary.Areas.Identity.Pages.Account;

// Replaces the built-in Log in page so it can be shown in Bulgarian and English. Same form fields and behaviour:
// wrong passwords are counted (lockout after 5, see LockoutSignInManager), errors from "Continue with Google"
// arrive in TempData["ErrorMessage"] (ExternalLogin.cshtml.cs).
[AllowAnonymous]
public class LoginModel(SignInManager<IdentityUser> signInManager, ILogger<LoginModel> logger) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public IList<AuthenticationScheme> ExternalLogins { get; private set; } = [];
    public string ReturnUrl { get; private set; } = "/";

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(string? returnUrl = null)
    {
        if (!string.IsNullOrEmpty(ErrorMessage)) ModelState.AddModelError(string.Empty, ErrorMessage);
        // Clear a half-finished external login, so a new attempt starts cleanly.
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        await LoadAsync(returnUrl);
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        await LoadAsync(returnUrl);
        if (!ModelState.IsValid) return Page();

        var result = await signInManager.PasswordSignInAsync(Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            logger.LogInformation("User logged in.");
            return LocalRedirect(ReturnUrl);
        }
        if (result.RequiresTwoFactor) return RedirectToPage("./LoginWith2fa", new { ReturnUrl, Input.RememberMe });
        if (result.IsLockedOut) return RedirectToPage("./Lockout");

        ModelState.AddModelError(string.Empty, Texts.T("Invalid login attempt."));
        return Page();
    }

    async Task LoadAsync(string? returnUrl)
    {
        ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl! : "/";
        ExternalLogins = (await signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
    }

    public class InputModel
    {
        [Required(ErrorMessage = Validation.Required), EmailAddress(ErrorMessage = Validation.Email), Display(Name = "Email")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = Validation.Required), DataType(DataType.Password), Display(Name = "Password")]
        public string Password { get; set; } = "";

        [Display(Name = "Remember me?")]
        public bool RememberMe { get; set; }
    }
}
