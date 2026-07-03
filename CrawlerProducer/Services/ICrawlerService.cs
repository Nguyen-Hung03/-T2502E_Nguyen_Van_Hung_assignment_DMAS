namespace CrawlerProducer.Services;

public interface ICrawlerService
{
    Task StartCrawlingAsync(CancellationToken cancellationToken = default);
}
