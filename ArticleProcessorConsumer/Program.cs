using ArticleProcessorConsumer.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NewsCrawler.Shared.Configuration;
using NewsCrawler.Shared.Data;
using NewsCrawler.Shared.Services;

var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Thiếu connection string 'DefaultConnection' trong appsettings.json.");

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

builder.Services.AddSingleton<ArticleUrlFilter>();
builder.Services.AddScoped<ArticleScraperService>();
builder.Services.AddScoped<ArticleSaveService>();
builder.Services.AddHostedService<RabbitMqConsumerWorker>();

var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();
    Console.WriteLine("Database migration hoàn tất.");
}

Console.WriteLine("=== Article Processor Consumer - VnExpress ===");
await host.RunAsync();
