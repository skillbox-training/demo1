using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Confluent.Kafka;
using ECom.Application.Abstractions;
using ECom.Domain.Entities;
using Microsoft.Extensions.Configuration;

namespace ECom.Infrastructure.Messaging;

public class KafkaCategoryEventPublisher : ICategoryEventPublisher, IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly string _topic;

    public KafkaCategoryEventPublisher(IConfiguration configuration)
    {
        var bootstrap = configuration["Kafka:BootstrapServers"];
        _topic = configuration["Kafka:CategoryTopic"] ?? "category-events";
        var config = new ProducerConfig
        {
            BootstrapServers = bootstrap
        };
        _producer = new ProducerBuilder<string, string>(config).Build();
    }

    public async Task PublishCreatedAsync(Category category, CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Serialize(new { type = "CategoryCreated", id = category.Id, name = category.Name });
        await _producer.ProduceAsync(_topic, new Message<string, string> { Key = category.Id.ToString(), Value = payload }, cancellationToken);
    }

    public async Task PublishUpdatedAsync(Category category, CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Serialize(new { type = "CategoryUpdated", id = category.Id, name = category.Name });
        await _producer.ProduceAsync(_topic, new Message<string, string> { Key = category.Id.ToString(), Value = payload }, cancellationToken);
    }

    public async Task PublishDeletedAsync(Guid categoryId, CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Serialize(new { type = "CategoryDeleted", id = categoryId });
        await _producer.ProduceAsync(_topic, new Message<string, string> { Key = categoryId.ToString(), Value = payload }, cancellationToken);
    }

    public void Dispose()
    {
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}
