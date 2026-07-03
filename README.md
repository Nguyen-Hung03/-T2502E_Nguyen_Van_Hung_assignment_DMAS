# Hệ thống thu thập và xử lý dữ liệu báo chí VnExpress

Hệ thống Web Crawler thu thập bài viết từ **VnExpress (chuyên mục Thể thao)**, giao tiếp bất đồng bộ qua **RabbitMQ** theo mô hình **Producer-Consumer**.

## Kiến trúc

```
CrawlerProducer  ──►  RabbitMQ (queue: crawler)  ──►  ArticleProcessorConsumer  ──►  MySQL
                              │
                              └──► Error Queue (crawler_error)
```

| Thành phần | Project | Nhiệm vụ |
|---|---|---|
| **Producer** | `CrawlerProducer` | Quét trang Thể thao, lọc URL, gửi vào RabbitMQ |
| **Consumer** | `ArticleProcessorConsumer` | Nhận URL, bóc tách nội dung, lưu MySQL |
| **Shared** | `NewsCrawler.Shared` | Model, DbContext, Migrations, URL Filter |

## Tech Stack

- C# / .NET 8.0
- HtmlAgilityPack + CssSelectors
- RabbitMQ
- MySQL + Pomelo Entity Framework Core

## Yêu cầu môi trường

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- [RabbitMQ](https://www.rabbitmq.com/download) (hoặc Docker)
- [MySQL 8](https://dev.mysql.com/downloads/) (hoặc Docker)

## Cấu hình nhanh với Docker

```powershell
docker compose up -d
```

- RabbitMQ Management: http://localhost:15672 (guest / guest)
- MySQL: `localhost:3306`, database `vnexpress_crawler`, user `root`, password `root`

## Cấu hình thủ công

### MySQL

Sửa connection string tại `ArticleProcessorConsumer/appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Port=3306;Database=vnexpress_crawler;User=root;Password=YOUR_PASSWORD;"
}
```

### RabbitMQ

Sửa tại `appsettings.json` của cả Producer và Consumer:

```json
"RabbitMq": {
  "HostName": "localhost",
  "QueueName": "crawler",
  "ErrorQueueName": "crawler_error"
}
```

## Database Migrations

Migration được lưu tại `NewsCrawler.Shared/Migrations/`.

**Tạo migration mới (nếu cần):**

```powershell
dotnet ef migrations add TenMigration --project NewsCrawler.Shared --startup-project ArticleProcessorConsumer --output-dir Migrations
```

**Áp dụng migration:**

```powershell
dotnet ef database update --project NewsCrawler.Shared --startup-project ArticleProcessorConsumer
```

> Consumer tự chạy `MigrateAsync()` khi khởi động.

## Chạy hệ thống

**Terminal 1 — Consumer (chạy trước):**

```powershell
cd ArticleProcessorConsumer
dotnet run
```

**Terminal 2 — Producer:**

```powershell
cd CrawlerProducer
dotnet run
```

**Chạy nhiều Consumer (đa nhiệm):**

Mở thêm terminal và chạy `dotnet run` trong `ArticleProcessorConsumer`. Hệ thống chống trùng lặp qua:
- Kiểm tra `AnyAsync` trước khi lưu
- Unique Index trên cột `Url`
- Bắt `DbUpdateException` khi race condition

## Cấu trúc mã nguồn

```
NewsCrawler.Shared/
├── Models/Article.cs              # Data Annotations (Required, StringLength)
├── Data/AppDbContext.cs             # EF Core, longtext, Unique Index
├── Data/AppDbContextFactory.cs      # Design-time cho Migrations
├── Configuration/RabbitMqOptions.cs
├── Services/ArticleUrlFilter.cs     # Lọc URL VnExpress
└── Migrations/

CrawlerProducer/
├── Services/CrawlerService.cs       # Thu thập link
├── Services/RabbitMqPublisher.cs    # Gửi byte[] vào queue
└── Program.cs                       # Dependency Injection

ArticleProcessorConsumer/
├── Services/ArticleScraperService.cs    # Bóc tách HTML
├── Services/ArticleSaveService.cs       # Lưu DB (Scoped)
├── Services/RabbitMqConsumerWorker.cs   # BackgroundService + IServiceScopeFactory
└── Program.cs
```

## Mapping yêu cầu chấm điểm

| Tiêu chí | Triển khai |
|---|---|
| Model + Validation | `[Required]`, `[StringLength]`, Unique Index `Url` |
| EF Core + Migration | `AppDbContext`, `Migrations/InitialCreate` |
| Producer thu thập link | `QuerySelectorAll("article h3.title-news a")` |
| Lọc URL | `ArticleUrlFilter` — chỉ vnexpress.net, loại video/quảng cáo |
| RabbitMQ durable | `QueueDeclare(durable: true)`, `Persistent = true` |
| BasicQos | `prefetchCount: 1` |
| IServiceScopeFactory | `RabbitMqConsumerWorker` tạo scope mỗi message |
| Error handling | try-catch + Error Queue `crawler_error` + BasicAck |
| Idempotency | AnyAsync + Unique Index + DbUpdateException |
| Logging | `ILogger<T>` hiển thị tại Terminal |

## Selector HTML (VnExpress)

| Trường | Selector |
|---|---|
| Tiêu đề | `h1.title-detail` |
| Mô tả | `p.description` |
| Nội dung | `article` (InnerHtml, đã remove h1 trùng) |

## Video demo

> Thêm link video demo tại đây sau khi quay xong.

## Nộp bài

1. Push mã nguồn lên GitHub (Public)
2. Đính kèm link video demo ở mục trên
3. Đảm bảo README hướng dẫn đầy đủ cách chạy
