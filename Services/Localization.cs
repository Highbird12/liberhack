using System.Collections.Frozen;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Localization;

namespace BookLibrary.Services;

// The site in Bulgarian and English.
//
// Text in the code and the views is written in English and looked up through IStringLocalizer<SiteText> (in views: T["..."]).
// Resources/bg.json holds the Bulgarian for each English text: "text" for the server, "script" for the few texts the
// browser scripts show (written into the page as window.L10N). A text missing from the file shows in English.
// The visitor picks the language with the EN / БГ switch (/language/bg or /language/en), which is kept in a cookie;
// without one they get Site:DefaultLanguage (Bulgarian unless set to "en").
public sealed class SiteText { }

public static class Languages
{
    public const string Bulgarian = "bg";
    public const string English = "en";
    public static readonly string[] All = [Bulgarian, English];

    public static bool IsBulgarian => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == Bulgarian;
    public static string Current => IsBulgarian ? Bulgarian : English;

    // Site:DefaultLanguage: "en" for English, anything else (or nothing) for Bulgarian.
    public static string Default(IConfiguration config) =>
        string.Equals(config["Site:DefaultLanguage"], English, StringComparison.OrdinalIgnoreCase) ? English : Bulgarian;

    public static void Configure(RequestLocalizationOptions o, string defaultLanguage)
    {
        var cultures = All.Select(c => new CultureInfo(c)).ToList();
        o.DefaultRequestCulture = new RequestCulture(defaultLanguage);
        o.SupportedCultures = cultures;
        o.SupportedUICultures = cultures;
        // Only the visitor's own choice counts (not the browser's language), so a first visit is always the default.
        o.RequestCultureProviders = [new CookieRequestCultureProvider()];
    }

    // The /language/{bg|en} switch: remember the choice for a year and go back to the page it was made on.
    public static IResult Switch(string lang, string? returnUrl, HttpContext http)
    {
        if (!All.Contains(lang)) return Results.NotFound();
        http.Response.Cookies.Append(CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(lang)),
            new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                IsEssential = true,
                HttpOnly = true,
                Secure = http.Request.IsHttps,
                SameSite = SameSiteMode.Lax,
                Path = "/",
            });
        return Results.LocalRedirect(IsLocal(returnUrl) ? returnUrl! : "/");
    }

    // Only paths on this site ("/..."), never "//other.site" or "/\other.site".
    static bool IsLocal(string? url) =>
        url is { Length: > 0 } && url[0] == '/' && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'));
}

public static class Translations
{
    static readonly (FrozenDictionary<string, string> Text, FrozenDictionary<string, string> Script) Bg = Load();

    public static IReadOnlyDictionary<string, string> Bulgarian => Bg.Text;
    public static IReadOnlyDictionary<string, string> BulgarianScript => Bg.Script;

    // The browser scripts' texts as JSON (escaped for a <script> tag by the default encoder).
    public static readonly string BulgarianScriptJson = JsonSerializer.Serialize(Bg.Script);

    static (FrozenDictionary<string, string>, FrozenDictionary<string, string>) Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("BookLibrary.Resources.bg.json")
            ?? throw new InvalidOperationException("Resources/bg.json is missing from the build.");
        using var doc = JsonDocument.Parse(stream, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        FrozenDictionary<string, string> Section(string name) =>
            doc.RootElement.TryGetProperty(name, out var s)
                ? s.EnumerateObject().ToFrozenDictionary(p => p.Name, p => p.Value.GetString() ?? p.Name)
                : FrozenDictionary<string, string>.Empty;
        return (Section("text"), Section("script"));
    }
}

// IStringLocalizer over the dictionary above. One instance serves every type (views, pages, controllers, form labels).
public sealed class TextLocalizer : IStringLocalizer
{
    public LocalizedString this[string name]
    {
        get
        {
            if (!Languages.IsBulgarian) return new LocalizedString(name, name);
            var found = Translations.Bulgarian.TryGetValue(name, out var bg);
            return new LocalizedString(name, found ? bg! : name, resourceNotFound: !found);
        }
    }

    public LocalizedString this[string name, params object[] arguments]
    {
        get
        {
            var text = this[name];
            return new LocalizedString(name, string.Format(CultureInfo.CurrentCulture, text.Value, arguments), text.ResourceNotFound);
        }
    }

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) =>
        Translations.Bulgarian.Select(p => new LocalizedString(p.Key, Languages.IsBulgarian ? p.Value : p.Key));
}

public sealed class TextLocalizerFactory : IStringLocalizerFactory
{
    readonly TextLocalizer _localizer = new();
    public IStringLocalizer Create(Type resourceSource) => _localizer;
    public IStringLocalizer Create(string baseName, string location) => _localizer;
}

// For code outside views (controllers, services): Texts.T(English text, args...) in the visitor's language.
public static class Texts
{
    static readonly TextLocalizer Localizer = new();
    public static string T(string text, params object[] arguments) =>
        arguments.Length == 0 ? Localizer[text].Value : Localizer[text, arguments].Value;
}

// Validation messages for form fields. A [Required] etc. gets translated only when it names its message, so the
// forms use these (the same English text as the defaults); {0} is the field's [Display] name, translated too.
public static class Validation
{
    public const string Required = "The {0} field is required.";
    public const string Email = "The {0} field is not a valid e-mail address.";
    public const string Length = "The {0} must be at least {2} and at max {1} characters long.";
    public const string MaxLength = "The field {0} must be a string with a maximum length of {1}.";
    public const string Range = "The field {0} must be between {1} and {2}.";
    public const string PasswordsMatch = "The password and confirmation password do not match.";

    // Messages for values that cannot be read at all (for example letters in a number field).
    public static void Configure(Microsoft.AspNetCore.Mvc.ModelBinding.Metadata.DefaultModelBindingMessageProvider m)
    {
        m.SetValueMustNotBeNullAccessor(v => Texts.T("The value '{0}' is invalid.", v));
        m.SetAttemptedValueIsInvalidAccessor((v, f) => Texts.T("The value '{0}' is not valid for {1}.", v, Texts.T(f)));
        m.SetValueIsInvalidAccessor(v => Texts.T("The value '{0}' is invalid.", v));
        m.SetValueMustBeANumberAccessor(f => Texts.T("The field {0} must be a number.", Texts.T(f)));
        m.SetMissingBindRequiredValueAccessor(f => Texts.T("A value for the '{0}' parameter or property was not provided.", Texts.T(f)));
        m.SetMissingKeyOrValueAccessor(() => Texts.T("A value is required."));
        m.SetUnknownValueIsInvalidAccessor(f => Texts.T("The supplied value is invalid for {0}.", Texts.T(f)));
        m.SetNonPropertyAttemptedValueIsInvalidAccessor(v => Texts.T("The value '{0}' is not valid.", v));
        m.SetNonPropertyUnknownValueIsInvalidAccessor(() => Texts.T("The supplied value is invalid."));
        m.SetNonPropertyValueMustBeANumberAccessor(() => Texts.T("The field must be a number."));
        m.SetMissingRequestBodyRequiredValueAccessor(() => Texts.T("A non-empty request body is required."));
    }
}

// Identity's messages (password rules, address already taken, expired links) in the visitor's language.
public sealed class TranslatedIdentityErrors : Microsoft.AspNetCore.Identity.IdentityErrorDescriber
{
    static Microsoft.AspNetCore.Identity.IdentityError E(Microsoft.AspNetCore.Identity.IdentityError e, string text, params object[] args) =>
        new() { Code = e.Code, Description = Texts.T(text, args) };

    public override Microsoft.AspNetCore.Identity.IdentityError DuplicateUserName(string userName) => E(base.DuplicateUserName(userName), "Username '{0}' is already taken.", userName);
    public override Microsoft.AspNetCore.Identity.IdentityError DuplicateEmail(string email) => E(base.DuplicateEmail(email), "Email '{0}' is already taken.", email);
    public override Microsoft.AspNetCore.Identity.IdentityError InvalidEmail(string? email) => E(base.InvalidEmail(email), "Email '{0}' is invalid.", email ?? "");
    public override Microsoft.AspNetCore.Identity.IdentityError InvalidUserName(string? userName) => E(base.InvalidUserName(userName), "Username '{0}' is invalid, can only contain letters or digits.", userName ?? "");
    public override Microsoft.AspNetCore.Identity.IdentityError InvalidToken() => E(base.InvalidToken(), "This link is not valid or has expired. Ask for a new one.");
    public override Microsoft.AspNetCore.Identity.IdentityError PasswordMismatch() => E(base.PasswordMismatch(), "Incorrect password.");
    public override Microsoft.AspNetCore.Identity.IdentityError PasswordTooShort(int length) => E(base.PasswordTooShort(length), "Passwords must be at least {0} characters.", length);
    public override Microsoft.AspNetCore.Identity.IdentityError PasswordRequiresUniqueChars(int uniqueChars) => E(base.PasswordRequiresUniqueChars(uniqueChars), "Passwords must use at least {0} different characters.", uniqueChars);
    public override Microsoft.AspNetCore.Identity.IdentityError PasswordRequiresNonAlphanumeric() => E(base.PasswordRequiresNonAlphanumeric(), "Passwords must have at least one non alphanumeric character.");
    public override Microsoft.AspNetCore.Identity.IdentityError PasswordRequiresDigit() => E(base.PasswordRequiresDigit(), "Passwords must have at least one digit ('0'-'9').");
    public override Microsoft.AspNetCore.Identity.IdentityError PasswordRequiresLower() => E(base.PasswordRequiresLower(), "Passwords must have at least one lowercase ('a'-'z').");
    public override Microsoft.AspNetCore.Identity.IdentityError PasswordRequiresUpper() => E(base.PasswordRequiresUpper(), "Passwords must have at least one uppercase ('A'-'Z').");
}
