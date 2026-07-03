using System.Text.RegularExpressions;

namespace NewsCrawler.Shared.Services;

public class ArticleUrlFilter
{
    private static readonly Regex ArticleIdPattern = new(@"-\d+\.html$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly string[] ExcludedPathSegments =
    [
        "/video/",
        "/quang-cao/",
        "/photo/",
        "/infographics/",
        "/tag/",
        "/interactive/"
    ];

    public string? NormalizeUrl(string href)
    {
        if (string.IsNullOrWhiteSpace(href))
            return null;

        href = href.Trim();

        if (href.StartsWith('#'))
            return null;

        if (href.StartsWith("//"))
            href = "https:" + href;
        else if (href.StartsWith('/'))
            href = "https://vnexpress.net" + href;

        if (!Uri.TryCreate(href, UriKind.Absolute, out var uri))
            return null;

        return uri.GetLeftPart(UriPartial.Path);
    }

    public bool IsValidArticleUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return false;

        if (!uri.Host.Equals("vnexpress.net", StringComparison.OrdinalIgnoreCase))
            return false;

        var path = uri.AbsolutePath.ToLowerInvariant();

        if (!path.EndsWith(".html"))
            return false;

        if (!ArticleIdPattern.IsMatch(path))
            return false;

        return !ExcludedPathSegments.Any(segment => path.Contains(segment, StringComparison.Ordinal));
    }

    public IEnumerable<string> FilterValidUrls(IEnumerable<string> rawUrls)
    {
        return rawUrls
            .Select(NormalizeUrl)
            .Where(url => url is not null)
            .Select(url => url!)
            .Where(IsValidArticleUrl)
            .Distinct(StringComparer.OrdinalIgnoreCase);
    }
}
