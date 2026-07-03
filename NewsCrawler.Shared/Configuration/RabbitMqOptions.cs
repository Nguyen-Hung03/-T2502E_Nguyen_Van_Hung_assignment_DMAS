namespace NewsCrawler.Shared.Configuration;

public class RabbitMqOptions
{
    public string HostName { get; set; } = "localhost";
    public string QueueName { get; set; } = "crawler";
    public string ErrorQueueName { get; set; } = "crawler_error";
}
