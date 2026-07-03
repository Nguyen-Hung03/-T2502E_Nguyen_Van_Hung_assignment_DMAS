using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NewsCrawler.Shared.Configuration;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace ArticleProcessorConsumer.Services;

public class RabbitMqConsumerWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqConsumerWorker> _logger;

    public RabbitMqConsumerWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqConsumerWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
        };

        using var connection = factory.CreateConnection();
        using var channel = connection.CreateModel();

        DeclareQueues(channel);

        channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.Received += async (_, eventArgs) =>
        {
            var url = Encoding.UTF8.GetString(eventArgs.Body.ToArray());

            try
            {
                using var scope = _scopeFactory.CreateScope();
                var saveService = scope.ServiceProvider.GetRequiredService<ArticleSaveService>();
                await saveService.ProcessAndSaveAsync(url, stoppingToken);

                channel.BasicAck(eventArgs.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[LỖI] Không xử lý được URL: {Url}", url);
                PublishToErrorQueue(channel, url, ex.Message);
                channel.BasicAck(eventArgs.DeliveryTag, multiple: false);
            }
        };

        channel.BasicConsume(
            queue: _options.QueueName,
            autoAck: false,
            consumer: consumer);

        _logger.LogInformation(
            "Consumer đang lắng nghe queue '{QueueName}'. Nhấn Ctrl+C để dừng.",
            _options.QueueName);

        stoppingToken.Register(() => _logger.LogInformation("Consumer đang dừng..."));

        return Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private void DeclareQueues(IModel channel)
    {
        channel.QueueDeclare(
            queue: _options.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null);

        channel.QueueDeclare(
            queue: _options.ErrorQueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null);
    }

    private void PublishToErrorQueue(IModel channel, string url, string errorMessage)
    {
        var payload = $"{url}|{errorMessage}";
        var body = Encoding.UTF8.GetBytes(payload);

        var properties = channel.CreateBasicProperties();
        properties.Persistent = true;

        channel.BasicPublish(
            exchange: string.Empty,
            routingKey: _options.ErrorQueueName,
            basicProperties: properties,
            body: body);

        _logger.LogWarning("Đã đẩy URL lỗi vào queue '{ErrorQueue}': {Url}", _options.ErrorQueueName, url);
    }
}
