using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Unicode;

namespace IndustryApp.Infrastructure.Notifications;

/// <summary>
/// Notifications/Templates/&lt;TYPE&gt;.html şablonunu (gömülü kaynak) {{title}}, {{body}} ve {{link}} yer tutucularıyla
/// doldurur. Türe özel şablon yoksa Default.html kullanılır. Değerler HTML olarak kodlanır.
/// </summary>
public static class EmailTemplateRenderer
{
    private const string Prefix = "IndustryApp.Infrastructure.Notifications.Templates.";
    private static readonly ConcurrentDictionary<string, string?> Cache = new();

    // Türkçe karakterler olduğu gibi kalır; yalnızca HTML'de anlamı olan karakterler kodlanır.
    private static readonly HtmlEncoder Encoder = HtmlEncoder.Create(UnicodeRanges.All);

    public static string Render(string type, string title, string body, string link)
    {
        var template = Load(type) ?? Load("Default")
            ?? throw new InvalidOperationException("Varsayılan e-posta şablonu (Default.html) bulunamadı.");

        return template
            .Replace("{{title}}", Encoder.Encode(title), StringComparison.Ordinal)
            .Replace("{{body}}", Encoder.Encode(body), StringComparison.Ordinal)
            .Replace("{{link}}", Encoder.Encode(link), StringComparison.Ordinal);
    }

    private static string? Load(string name) => Cache.GetOrAdd(name, static n =>
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream($"{Prefix}{n}.html");
        if (stream is null)
            return null;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    });
}
