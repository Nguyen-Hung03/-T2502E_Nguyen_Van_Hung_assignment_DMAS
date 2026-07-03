namespace CrawlerProducer.Services;

public interface IRabbitMqPublisher
{
    void PublishUrls(IEnumerable<string> urls);
}
