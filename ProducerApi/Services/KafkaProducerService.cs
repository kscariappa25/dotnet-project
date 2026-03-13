using Confluent.Kafka;
using System.Text.Json;
using ProducerApi.Models;

namespace ProducerApi.Services;

public class KafkaProducerService : IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly string _topic;
    private readonly ILogger<KafkaProducerService> _logger;

    public KafkaProducerService(IConfiguration config, ILogger<KafkaProducerService> logger)
    {
        _logger = logger;
        _topic  = config["Kafka:Topic"] ?? "sample-events";

        var bootstrapServers = config["Kafka:BootstrapServers"] ?? "localhost:9092";

        var producerConfig = new ProducerConfig
        {
            BootstrapServers         = bootstrapServers,
            SecurityProtocol         = SecurityProtocol.SaslSsl,
            SaslMechanism            = SaslMechanism.OAuthBearer,
            ClientId                 = "producer-api",
            Acks                     = Acks.All,
            EnableIdempotence        = true,
            MessageSendMaxRetries    = 3,
        };

        // Use plain text for local dev if no MSK endpoint configured
        if (bootstrapServers.Contains("localhost"))
        {
            producerConfig.SecurityProtocol = SecurityProtocol.Plaintext;
            producerConfig.SaslMechanism    = null;
        }

        _producer = new ProducerBuilder<string, string>(producerConfig).Build();
    }

    public async Task<string> PublishAsync(SampleEvent evt)
    {
        var json    = JsonSerializer.Serialize(evt);
        var message = new Message<string, string> { Key = evt.EventId, Value = json };

        try
        {
            var result = await _producer.ProduceAsync(_topic, message);
            _logger.LogInformation("Event {EventId} published to {Topic} [{Partition}@{Offset}]",
                evt.EventId, result.Topic, result.Partition, result.Offset);
            return result.Offset.ToString();
        }
        catch (ProduceException<string, string> ex)
        {
            _logger.LogError(ex, "Failed to publish event {EventId}", evt.EventId);
            throw;
        }
    }

    public void Dispose() => _producer?.Dispose();
}
