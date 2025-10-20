using System.Text.Json;
using Confluent.Kafka;

namespace BuildingBlocks.Messaging;

public interface IKafkaProducer
{
    Task ProduceAsync<T>(string topic, T message, CancellationToken ct = default);
}

public interface IKafkaConsumer : IDisposable
{
    void StartConsuming<T>(string topic, string groupId, Func<T, Task> handler, CancellationToken ct = default);
}

public sealed class KafkaProducer : IKafkaProducer
{
    private readonly IProducer<string, string> _producer;

    public KafkaProducer(string bootstrapServers)
    {
        var config = new ProducerConfig { BootstrapServers = bootstrapServers };
        _producer = new ProducerBuilder<string, string>(config).Build();
    }

    public async Task ProduceAsync<T>(string topic, T message, CancellationToken ct = default)
    {
        var payload = JsonSerializer.Serialize(message);
        await _producer.ProduceAsync(topic, new Message<string, string>
        {
            Key = Guid.NewGuid().ToString(),
            Value = payload
        }, ct);
    }
}

public sealed class KafkaConsumer : IKafkaConsumer
{
    private IConsumer<string, string>? _consumer;

    public void StartConsuming<T>(string topic, string groupId, Func<T, Task> handler, CancellationToken ct = default)
    {
        var bootstrapServers = Environment.GetEnvironmentVariable("KAFKA_BOOTSTRAP_SERVERS") ?? "localhost:9092";
        var config = new ConsumerConfig
        {
            BootstrapServers = bootstrapServers,
            GroupId = groupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = true
        };
        _consumer = new ConsumerBuilder<string, string>(config).Build();
        _consumer.Subscribe(topic);

        _ = Task.Run(async () =>
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    var cr = _consumer.Consume(ct);
                    if (cr is null) continue;
                    var msg = JsonSerializer.Deserialize<T>(cr.Message.Value);
                    if (msg is not null)
                    {
                        await handler(msg);
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch
                {
                    // swallow and continue
                }
            }
        }, ct);
    }

    public void Dispose()
    {
        _consumer?.Close();
        _consumer?.Dispose();
    }
}
