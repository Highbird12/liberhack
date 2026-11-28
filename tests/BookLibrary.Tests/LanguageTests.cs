using System.Net;
using System.Text.RegularExpressions;
using BookLibrary.Services;
using BookLibrary.Tests.Infrastructure;
using Microsoft.AspNetCore.Hosting;

namespace BookLibrary.Tests;

// The site as a first-time visitor sees it: Bulgarian (the other tests run in English, see AppFactory).
public class BulgarianAppFactory : AppFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Site:DefaultLanguage", "bg");
    }
}

public class LanguageTests(BulgarianAppFactory app) : IClassFixture<BulgarianAppFactory>
{
    [Fact]
    public async Task A_first_visit_is_in_Bulgarian()
    {
        var html = await app.NewBrowser().PageAsync("/");
        Assert.Contains("<html lang=\"bg\"", html);
        var text = Browser.Parse(html).Body!.TextContent;
        Assert.Contains("Книги за четене", text);
        Assert.Contains("Разгледай библиотеката", text);
        Assert.Contains("window.L10N", html);   // the browser scripts get their Bulgarian texts too
    }

    [Fact]
    public async Task The_switch_remembers_English_and_returns_to_the_same_page()
    {
        var b = app.NewBrowser();
        var library = await b.PageAsync("/Library");
        Assert.Contains("href=\"/language/en?returnUrl=%2FLibrary\"", library);

        using var res = await b.Client.GetAsync("/language/en?returnUrl=%2FLibrary");
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.Equal("/Library", res.Headers.Location?.ToString());
        Assert.Contains(res.Headers.GetValues("Set-Cookie"), c => c.StartsWith(".AspNetCore.Culture=c%3Den%7Cuic%3Den") && c.Contains("httponly"));

        var english = await b.PageAsync("/Library");
        Assert.Contains("<html lang=\"en\"", english);
        Assert.DoesNotContain("window.L10N", english);
        Assert.Contains("Library", Browser.Parse(english).QuerySelector("h1")!.TextContent);

        (await b.Client.GetAsync("/language/bg?returnUrl=%2FLibrary")).Dispose();
        Assert.Contains("Библиотека", Browser.Parse(await b.PageAsync("/Library")).QuerySelector("h1")!.TextContent);
    }

    [Theory]
    [InlineData("//evil.example/")]
    [InlineData("/\\evil.example/")]
    [InlineData("https://evil.example/")]
    [InlineData("")]
    public async Task The_switch_never_sends_visitors_to_another_site(string returnUrl)
    {
        using var res = await app.NewBrowser().Client.GetAsync("/language/en?returnUrl=" + Uri.EscapeDataString(returnUrl));
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.Equal("/", res.Headers.Location?.ToString());
    }

    [Fact]
    public async Task An_unknown_language_is_not_found()
    {
        using var res = await app.NewBrowser().Client.GetAsync("/language/de?returnUrl=%2F");
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task Log_in_page_and_its_messages_are_in_Bulgarian()
    {
        var b = app.NewBrowser();
        var page = await b.PageAsync("/Identity/Account/Login");
        Assert.Contains("data-val-required=\"Полето „Имейл“ е задължително.\"", WebUtility.HtmlDecode(page));   // checked in the browser too

        using var res = await b.LoginAsync("nobody@test.local", "Wrong123!x");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var text = Browser.Parse(await res.Content.ReadAsStringAsync()).Body!.TextContent;
        Assert.Contains("Грешен имейл или парола.", text);
        Assert.Contains("Забравена парола?", text);
    }

    [Fact]
    public async Task Password_rules_from_Identity_are_in_Bulgarian()
    {
        using var res = await app.NewBrowser().RegisterAsync("weak-bg@test.local", "abcdefg");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var text = Browser.Parse(await res.Content.ReadAsStringAsync()).Body!.TextContent;
        Assert.Contains("Паролата трябва да съдържа поне една цифра (0-9).", text);
    }

    [Fact]
    public async Task Book_form_errors_are_in_Bulgarian()
    {
        var admin = await app.AdminAsync();
        using var res = await admin.PostFormAsync("/AdminBooks/Create", "/AdminBooks/Create",
            new() { ["Title"] = "", ["Author"] = "Someone", ["Nationality"] = "Bulgarian", ["Year"] = "abc" });
        var text = Browser.Parse(await res.Content.ReadAsStringAsync()).Body!.TextContent;
        Assert.Contains("Полето „Заглавие“ е задължително.", text);
        Assert.Contains("Стойността „abc“ не е валидна за „Година на първо издание“.", text);
    }
}

// Every English text the code shows has a Bulgarian one in Resources/bg.json (otherwise it would show in English).
public class TranslationFileTests
{
    static readonly string Root = FindRoot();

    static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "BookLibrary.csproj"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("BookLibrary.csproj not found above " + AppContext.BaseDirectory);
    }

    static IEnumerable<string> Files(string pattern, params string[] folders) =>
        folders.SelectMany(f => Directory.EnumerateFiles(Path.Combine(Root, f), pattern, SearchOption.AllDirectories));

    const string Str = "\"((?:[^\"\\\\]|\\\\.)*)\"";

    static IEnumerable<string> Matches(string text, string pattern) =>
        Regex.Matches(text, pattern).Select(m => Regex.Unescape(m.Groups[1].Value));

    static IEnumerable<string> ServerTexts()
    {
        foreach (var file in Files("*.cshtml", "Views", "Areas"))
            foreach (var t in Matches(File.ReadAllText(file), @"\bT\[" + Str)) yield return t;

        foreach (var file in Files("*.cs", "Controllers", "Services", "Models", "Areas"))
        {
            var code = File.ReadAllText(file);
            foreach (var pattern in new[] { @"Texts\.T\(" + Str, @"Display\(Name = " + Str, @"ErrorMessage = " + Str, @"E\(base\.\w+\([^)]*\), " + Str })
                foreach (var t in Matches(code, pattern)) yield return t;
            var validation = Regex.Match(code, @"class Validation\s*\{(.*?)\n\}", RegexOptions.Singleline);
            if (validation.Success)
                foreach (var t in Matches(validation.Groups[1].Value, @"const string \w+ = " + Str)) yield return t;
        }
    }

    static IEnumerable<string> ScriptTexts() =>
        Files("*.js", "wwwroot/js", "wwwroot/landing")
            .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"\bt\('((?:[^'\\]|\\.)*)'\)").Select(m => m.Groups[1].Value.Replace("\\'", "'")));

    [Fact]
    public void Every_server_text_has_a_Bulgarian_translation()
    {
        var texts = ServerTexts().ToHashSet();
        Assert.True(texts.Count > 200, $"only {texts.Count} texts found; did the patterns stop matching?");
        Assert.Empty(texts.Where(t => !Translations.Bulgarian.ContainsKey(t)).Order());
    }

    [Fact]
    public void Every_script_text_has_a_Bulgarian_translation()
    {
        var texts = ScriptTexts().ToHashSet();
        Assert.NotEmpty(texts);
        Assert.Empty(texts.Where(t => !Translations.BulgarianScript.ContainsKey(t)).Order());
    }

    [Fact]
    public void Translations_keep_the_placeholders_of_the_English_text()
    {
        static string Holes(string s) => string.Join(",", Regex.Matches(s, @"\{\d+\}").Select(m => m.Value).Order());
        var wrong = Translations.Bulgarian.Concat(Translations.BulgarianScript)
            .Where(p => Holes(p.Key) != Holes(p.Value))
            .Select(p => $"{p.Key} => {p.Value}");
        Assert.Empty(wrong);
    }
}
