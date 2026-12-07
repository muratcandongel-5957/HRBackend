using System.Text.Json;
using Confluent.Kafka;
using HR.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HR.Infrastructure.Messaging;

public sealed class ProbeConsumer(
    IServiceScopeFactory scopeFactory,
    IOptions<KafkaOptions> options,
    ILogger<ProbeConsumer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                // Yeni consumer, son commit edilmemiş mesajdan tekrar başlar.
                // Başarısız mesaj atlanıp sonraki mesajın offset'i commit edilmez.
                logger.LogError(exception, "Mesaj işlenemedi; 5 saniye sonra yeniden denenecek.");
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }

    private async Task ConsumeAsync(CancellationToken stoppingToken)
    {
        using var consumer = new ConsumerBuilder<string, string>(new ConsumerConfig
        {
            BootstrapServers = options.Value.BootstrapServers,
            GroupId = options.Value.GroupId,
            ClientId = "hr-probe-consumer",
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false,
            EnableAutoOffsetStore = false,
            AllowAutoCreateTopics = false
        }).Build();

        consumer.Subscribe(options.Value.Topic);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var result = consumer.Consume(stoppingToken);
                var message = JsonSerializer.Deserialize<ProbeMessage>(result.Message.Value)
                    ?? throw new JsonException("Boş Kafka mesajı.");

                if (message.Id == Guid.Empty || string.IsNullOrWhiteSpace(message.Content) || message.Content.Length > 500)
                {
                    throw new JsonException("Geçersiz altyapı mesajı.");
                }

                await using var scope = scopeFactory.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<HRDbContext>();

                if (!await db.ReceivedMessages.AnyAsync(x => x.Id == message.Id, stoppingToken))
                {
                    db.ReceivedMessages.Add(new ReceivedMessage
                    {
                        Id = message.Id,
                        Content = message.Content,
                        SentAt = message.SentAt,
                        ReceivedAt = DateTimeOffset.UtcNow
                    });

                    try
                    {
                        await db.SaveChangesAsync(stoppingToken);
                    }
                    catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
                    {
                        // Rebalance sırasında aynı kimlik başka consumer tarafından kaydedilmiş olabilir.
                        logger.LogInformation("Mesaj {MessageId} zaten kaydedilmiş.", message.Id);
                    }
                }

                // MSSQL kaydı başarılı olduktan sonra offset ilerletilir.
                consumer.Commit(result);
                logger.LogInformation("Mesaj {MessageId} işlendi. Offset: {Offset}", message.Id, result.Offset.Value);
            }
        }
        finally
        {
            consumer.Close();
        }
    }
}
