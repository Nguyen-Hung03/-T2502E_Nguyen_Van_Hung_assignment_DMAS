using HtmlAgilityPack;
using Microsoft.Extensions.Logging;

namespace ArticleProcessorConsumer.Services;

public class ArticleScraperService
{
    private readonly ILogger<ArticleScraperService> _logger;

    public ArticleScraperService(ILogger<ArticleScraperService> logger)
    {
        _logger = logger;
    }

    public async Task<ScrapedArticle> ScrapeAsync(string url, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Đang bóc tách nội dung từ: {Url}", url);

        var web = new HtmlWeb();
        var html = await web.LoadFromWebAsync(url, cancellationToken);
        var document = html.DocumentNode;

        var titleNode = document.QuerySelector("h1.title-detail");
        var descriptionNode = document.QuerySelector("p.description");
        var articleNode = document.QuerySelector("article");

        if (articleNode is null)
        {
            throw new InvalidOperationException("Không tìm thấy thẻ article trong trang bài viết.");
        }

        articleNode.QuerySelector("div.section-inner.inset-column.special-column h1")?.Remove();

        var title = HtmlEntity.DeEntitize(titleNode?.InnerText.Trim() ?? string.Empty);
        var description = HtmlEntity.DeEntitize(descriptionNode?.InnerText.Trim() ?? string.Empty);
        var content = articleNode.InnerHtml;

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new InvalidOperationException("Không tìm thấy tiêu đề bài viết (h1.title-detail).");
        }

        return new ScrapedArticle(title, description, content);
    }
}

public record ScrapedArticle(string Title, string Description, string Content);
