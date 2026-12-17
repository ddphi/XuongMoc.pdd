using Microsoft.AspNetCore.Html;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace DevXuongMoc.Web.Helpers;

public static class PageContent
{
    private static readonly HashSet<string> AllowedTags = new()
    {
        "p","div","h2","h3","h4","h5","h6","ul","ol","li","b","strong","em","i","u",
        "s","small","blockquote","figure","figcaption","table","thead","tbody","tr","td","th"
    };

    public static bool IsWebUrl(string? value) =>
        !string.IsNullOrWhiteSpace(value) && !value.Contains('\\') && !value.Any(char.IsControl)
        && ((value.StartsWith('/') && !value.StartsWith("//")) ||
            (Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme is "https" or "http"));

    // Tách đoạn chữ, chú thích và thẻ HTML cơ bản do Admin nhập.
    private static readonly Regex Parts = new(
        """<!--.*?-->|<(?<end>/)?(?<tag>[A-Za-z][A-Za-z0-9:-]*)(?<attrs>[\s/](?:[^<>"']|"[^"]*"|'[^']*')*)?>|(?<text>[^<]+|<)""",
        RegexOptions.Singleline | RegexOptions.NonBacktracking);

    private static readonly Regex Attributes = new(
        """\s+(?<key>[\w:-]+)\s*=\s*(?:"(?<val>[^"]*)"|'(?<val>[^']*)'|(?<val>[^\s"'<>]+))""",
        RegexOptions.NonBacktracking);

    private static string Attribute(string attributes, string key)
    {
        foreach (Match pair in Attributes.Matches(attributes))
            if (pair.Groups["key"].Value.Equals(key, StringComparison.OrdinalIgnoreCase))
                return WebUtility.HtmlDecode(pair.Groups["val"].Value);
        return "";
    }

    // Dựng lại HTML từ những thẻ được phép. Luôn mã hóa chữ và giá trị thuộc tính.
    public static (HtmlString Html, string Text, string? Image) Read(string? value)
    {
        var html = new StringBuilder();
        var text = new StringBuilder();
        var opened = new Stack<string>();
        string? image = null;
        string? skipUntil = null;

        foreach (Match part in Parts.Matches(value ?? ""))
        {
            var tag = part.Groups["tag"].Value.ToLowerInvariant();
            bool closing = part.Groups["end"].Success;
            if (skipUntil != null)
            {
                if (closing && tag == skipUntil) skipUntil = null;
                continue;
            }
            if (part.Groups["text"].Success)
            {
                var content = WebUtility.HtmlDecode(part.Value);
                html.Append(WebUtility.HtmlEncode(content));
                text.Append(content);
                continue;
            }
            if (closing)
            {
                // Chỉ đóng thẻ do chính hàm này đã mở.
                if (opened.Contains(tag))
                    while (opened.TryPop(out var name))
                    {
                        html.Append($"</{name}>");
                        if (name == tag) break;
                    }
                if (tag is "p" or "div" or "li" or "h2" or "h3" or "h4" or "h5" or "h6" or "td" or "th" or "tr")
                    text.Append(' ');
                continue;
            }
            if (tag is "script" or "style" or "iframe" or "object" or "svg" or "template" or "head")
            {
                if (!part.Value.EndsWith("/>")) skipUntil = tag;
                continue;
            }
            if (tag == "br")
            {
                html.Append("<br>");
                text.Append(' ');
                continue;
            }
            var attrs = part.Groups["attrs"].Value;
            if (tag == "img")
            {
                var src = Attribute(attrs, "src").Trim();
                if (!IsWebUrl(src)) continue;
                image ??= src;
                var alt = Attribute(attrs, "alt");
                html.Append($"<img src=\"{WebUtility.HtmlEncode(src)}\" alt=\"{WebUtility.HtmlEncode(alt)}\" loading=\"lazy\">");
                continue;
            }
            if (opened.Count >= 60) continue;
            if (tag == "a")
            {
                var href = Attribute(attrs, "href").Trim();
                if (!IsWebUrl(href)) continue;
                html.Append($"<a href=\"{WebUtility.HtmlEncode(href)}\">");
            }
            else if (AllowedTags.Contains(tag)) html.Append($"<{tag}>");
            else continue;
            opened.Push(tag);
        }

        while (opened.TryPop(out var tagName)) html.Append($"</{tagName}>");
        return (new HtmlString(html.ToString()), Regex.Replace(text.ToString(), @"\s+", " ").Trim(), image);
    }

    public static string Money(decimal price) =>
        price.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("vi-VN")) + " VNĐ";
}
