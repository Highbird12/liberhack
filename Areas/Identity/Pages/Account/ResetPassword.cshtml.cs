using System.ComponentModel.DataAnnotations;
using System.Text;
using BookLibrary.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace BookLibrary.Areas.Identity.Pages.Account;

// Replaces the built-in "Reset password" page (translated). The links come from "Forgot password" emails and from
// admins (Users page); both encode the token with WebEncoders.Base64UrlEncode.
[AllowAnonymous]
public class ResetPasswordModel(UserManager<IdentityUser> users) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public IActionResult OnGet(string? code = null)
    {
        if (code == null) return BadRequest(Texts.T("A code must be supplied for password reset."));
        Input = new InputModel { Code = code };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        var user = await users.FindByEmailAsync(Input.Email.Trim());
        // Same page whether or not the address has an account, so this form can't be used to find out which do.
        if (user == null) return RedirectToPage("./ResetPasswordConfirmation");

        string token;
        try { token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(Input.Code)); }
        catch (FormatException)
        {
            ModelState.AddModelError(string.Empty, Texts.T("This reset link is not valid. Ask for a new one."));
            return Page();
        }

        var result = await users.ResetPasswordAsync(user, token, Input.Password);
        if (result.Succeeded) return RedirectToPage("./ResetPasswordConfirmation");

        foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
        return Page();
    }

    public class InputModel
    {
        [Required(ErrorMessage = Validation.Required), EmailAddress(ErrorMessage = Validation.Email), Display(Name = "Email")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = Validation.Required), StringLength(100, MinimumLength = 6, ErrorMessage = Validation.Length)]
        [DataType(DataType.Password), Display(Name = "Password")]
        public string Password { get; set; } = "";

        [DataType(DataType.Password), Display(Name = "Confirm password")]
        [Compare(nameof(Password), ErrorMessage = Validation.PasswordsMatch)]
        public string ConfirmPassword { get; set; } = "";

        [Required]
        public string Code { get; set; } = "";
    }
}
