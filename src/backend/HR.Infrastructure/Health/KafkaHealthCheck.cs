using Confluent.Kafka;
using HR.Infrastructure.Messaging;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace HR.Infrastructure.Health;

public sealed class KafkaHealthCheck(IOptions<KafkaOptions> options) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        using var client = new AdminClientBuilder(new AdminClientConfig
        {
            BootstrapServers = options.Value.BootstrapServers,
            SocketTimeoutMs = 3000,
            AllowAutoCreateTopics = false
        }).Build();
        var metadata = client.GetMetadata(options.Value.Topic, TimeSpan.FromSeconds(3));
        var topic = metadata.Topics.SingleOrDefault(x => x.Topic == options.Value.Topic);
        var healthy = topic is not null && !topic.Error.IsError && topic.Partitions.Count > 0
            && topic.Partitions.All(x => !x.Error.IsError && x.Leader >= 0);

        return Task.FromResult(healthy
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Kafka topic hazır değil."));
    }
}
