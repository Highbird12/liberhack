using System.ComponentModel.DataAnnotations;
using BookLibrary.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BookLibrary.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class RegisterModel(
    SignInManager<IdentityUser> signInManager,
    UserManager<IdentityUser> userManager) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string ReturnUrl { get; private set; } = "/";
    public IList<AuthenticationScheme> ExternalLogins { get; private set; } = new List<AuthenticationScheme>();

    public async Task OnGetAsync(string? returnUrl = null)
    {
        await LoadPageAsync(returnUrl);
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        await LoadPageAsync(returnUrl);
        if (!ModelState.IsValid) return Page();

        var user = new IdentityUser { UserName = Input.Email, Email = Input.Email };
        var result = await userManager.CreateAsync(user, Input.Password);
        if (result.Succeeded)
        {
            await signInManager.SignInAsync(user, isPersistent: false);
            return LocalRedirect(ReturnUrl);
        }

        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error.Description);
        return Page();
    }

    async Task LoadPageAsync(string? returnUrl)
    {
        ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl! : "/";
        ExternalLogins = (await signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
    }

    public class InputModel
    {
        [Required(ErrorMessage = Validation.Required), EmailAddress(ErrorMessage = Validation.Email), Display(Name = "Email")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = Validation.Required), StringLength(100, MinimumLength = 6, ErrorMessage = Validation.Length)]
        [DataType(DataType.Password), Display(Name = "Password")]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = Validation.Required), DataType(DataType.Password), Display(Name = "Confirm password")]
        [Compare(nameof(Password), ErrorMessage = Validation.PasswordsMatch)]
        public string ConfirmPassword { get; set; } = "";
    }
}
