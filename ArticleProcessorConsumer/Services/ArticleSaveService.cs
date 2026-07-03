using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NewsCrawler.Shared.Data;
using NewsCrawler.Shared.Models;

namespace ArticleProcessorConsumer.Services;

public class ArticleSaveService
{
    private readonly AppDbContext _dbContext;
    private readonly ArticleScraperService _scraper;
    private readonly ILogger<ArticleSaveService> _logger;

    public ArticleSaveService(
        AppDbContext dbContext,
        ArticleScraperService scraper,
        ILogger<ArticleSaveService> logger)
    {
        _dbContext = dbContext;
        _scraper = scraper;
        _logger = logger;
    }

    public async Task ProcessAndSaveAsync(string url, CancellationToken cancellationToken = default)
    {
        var normalizedUrl = url.Split('#')[0].Trim();

        _logger.LogInformation("Đang xử lý URL: {Url}", normalizedUrl);

        if (await _dbContext.Articles.AnyAsync(a => a.Url == normalizedUrl, cancellationToken))
        {
            _logger.LogInformation("[BỎ QUA] URL đã tồn tại: {Url}", normalizedUrl);
            return;
        }

        var scraped = await _scraper.ScrapeAsync(normalizedUrl, cancellationToken);

        var article = new Article
        {
            Title = scraped.Title,
            Description = scraped.Description,
            Content = scraped.Content,
            Url = normalizedUrl,
            CrawledAt = DateTime.Now
        };

        try
        {
            _dbContext.Articles.Add(article);
            await _dbContext.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Đã lưu bài viết: [{Title}]", scraped.Title);
        }
        catch (DbUpdateException ex) when (IsDuplicateUrlException(ex))
        {
            _logger.LogInformation(
                "[BỎ QUA] URL đã được consumer khác lưu trước: {Url}",
                normalizedUrl);
        }
    }

    private static bool IsDuplicateUrlException(DbUpdateException ex)
    {
        return ex.InnerException?.Message.Contains("Duplicate", StringComparison.OrdinalIgnoreCase) == true
            || ex.InnerException?.Message.Contains("duplicate", StringComparison.OrdinalIgnoreCase) == true;
    }
}
