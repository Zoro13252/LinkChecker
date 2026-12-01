using System.Text.RegularExpressions;

namespace RestAPI.Application.Services;

public static class LinkParser1
{
    // Matches http/https URLs and bare domains
    private static readonly Regex UrlRegex = new Regex(
        @"(https?:\/\/[^\s,;|""']+)|((?:www\.)[^\s,;|""']+)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static List<string> Parse(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return new List<string>();

        var matches = UrlRegex.Matches(input)
            .Select(m => m.Value.Trim().TrimEnd('.', ')', ']'))
            .Where(IsValidUrl)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return matches;
    }

    private static bool IsValidUrl(string url)
    {
        if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            url = "https://" + url;

        return Uri.TryCreate(url, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}