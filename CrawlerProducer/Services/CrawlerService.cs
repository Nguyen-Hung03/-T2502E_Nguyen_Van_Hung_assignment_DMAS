using HtmlAgilityPack;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NewsCrawler.Shared.Configuration;
using NewsCrawler.Shared.Services;

namespace CrawlerProducer.Services;

public class CrawlerService : ICrawlerService
{
    private const string SourceUrl = "https://vnexpress.net/the-thao";

    private readonly IRabbitMqPublisher _publisher;
    private readonly ArticleUrlFilter _urlFilter;
    private readonly ILogger<CrawlerService> _logger;

    public CrawlerService(
        IRabbitMqPublisher publisher,
        ArticleUrlFilter urlFilter,
        ILogger<CrawlerService> logger)
    {
        _publisher = publisher;
        _urlFilter = urlFilter;
        _logger = logger;
    }

    public Task StartCrawlingAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Đang quét chuyên mục Thể thao: {SourceUrl}", SourceUrl);

        var web = new HtmlWeb();
        var doc = web.Load(SourceUrl);

        var linkNodes = doc.DocumentNode.QuerySelectorAll("article h3.title-news a");
        var rawLinks = linkNodes
            .Select(node => node.GetAttributeValue("href", string.Empty))
            .Where(href => !string.IsNullOrWhiteSpace(href))
            .ToList();

        var validLinks = _urlFilter.FilterValidUrls(rawLinks).ToList();

        _logger.LogInformation(
            "Tìm thấy {RawCount} link, {ValidCount} link bài viết hợp lệ.",
            rawLinks.Count,
            validLinks.Count);

        if (validLinks.Count == 0)
        {
            _logger.LogWarning("Không có link hợp lệ để gửi vào queue.");
            return Task.CompletedTask;
        }

        _publisher.PublishUrls(validLinks);
        return Task.CompletedTask;
    }
}
