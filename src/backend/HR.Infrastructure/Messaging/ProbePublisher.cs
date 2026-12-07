using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Options;

namespace HR.Infrastructure.Messaging;

public sealed class ProbePublisher : IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly string _topic;

    public ProbePublisher(IOptions<KafkaOptions> options)
    {
        _topic = options.Value.Topic;
        _producer = new ProducerBuilder<string, string>(new ProducerConfig
        {
            BootstrapServers = options.Value.BootstrapServers,
            ClientId = "hr-api-producer",
            EnableIdempotence = true,
            Acks = Acks.All,
            MessageTimeoutMs = 10000,
            AllowAutoCreateTopics = false
        }).Build();
    }

    public Task<DeliveryResult<string, string>> PublishAsync(ProbeMessage message, CancellationToken cancellationToken) =>
        _producer.ProduceAsync(_topic, new Message<string, string>
        {
            Key = message.Id.ToString(),
            Value = JsonSerializer.Serialize(message)
        }, cancellationToken);

    public void Dispose() => _producer.Dispose();
}
