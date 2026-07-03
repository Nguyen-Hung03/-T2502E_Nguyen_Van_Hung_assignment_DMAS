using CrawlerProducer.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NewsCrawler.Shared.Configuration;
using NewsCrawler.Shared.Services;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));
builder.Services.AddSingleton<ArticleUrlFilter>();
builder.Services.AddSingleton<IRabbitMqPublisher, RabbitMqPublisher>();
builder.Services.AddSingleton<ICrawlerService, CrawlerService>();

var host = builder.Build();

Console.WriteLine("=== Crawler Producer - VnExpress Thể thao ===");

using var scope = host.Services.CreateScope();
var crawler = scope.ServiceProvider.GetRequiredService<ICrawlerService>();
await crawler.StartCrawlingAsync();

Console.WriteLine("Hoàn tất.");
