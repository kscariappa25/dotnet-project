using Confluent.Kafka;
using System.Text.Json;
using ConsumerApi.Models;

namespace ConsumerApi.Services;

public class KafkaConsumerService : BackgroundService
{
    private readonly IConfiguration _config;
    private readonly EventStoreService _store;
    private readonly ILogger<KafkaConsumerService> _logger;

    public KafkaConsumerService(
        IConfiguration config,
        EventStoreService store,
        ILogger<KafkaConsumerService> logger)
    {
        _config = config;
        _store  = store;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var bootstrapServers = _config["Kafka:BootstrapServers"] ?? "localhost:9092";
        var topic            = _config["Kafka:Topic"]            ?? "sample-events";
        var groupId          = _config["Kafka:GroupId"]          ?? "consumer-api-group";

        var consumerConfig = new ConsumerConfig
        {
            BootstrapServers  = bootstrapServers,
            GroupId           = groupId,
            AutoOffsetReset   = AutoOffsetReset.Earliest,
            EnableAutoCommit  = true,
            SecurityProtocol  = SecurityProtocol.SaslSsl,
            SaslMechanism     = SaslMechanism.OAuthBearer,
        };

        // Use plain text for local dev
        if (bootstrapServers.Contains("localhost"))
        {
            consumerConfig.SecurityProtocol = SecurityProtocol.Plaintext;
            consumerConfig.SaslMechanism    = null;
        }

        using var consumer = new ConsumerBuilder<string, string>(consumerConfig).Build();
        consumer.Subscribe(topic);

        _logger.LogInformation("Consumer started, listening on topic: {Topic}", topic);

        await Task.Run(() =>
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var result = consumer.Consume(TimeSpan.FromSeconds(1));
                    if (result == null) continue;

                    var evt = JsonSerializer.Deserialize<SampleEvent>(result.Message.Value);
                    if (evt == null) continue;

                    var received = new ReceivedEvent
                    {
                        EventId   = evt.EventId,
                        EventType = evt.EventType,
                        Payload   = evt.Payload,
                        Timestamp = evt.Timestamp,
                        Partition = result.Partition.Value,
                        Offset    = result.Offset.Value
                    };

                    _store.Add(received);
                    _logger.LogInformation(
                        "Consumed event {EventId} from [{Partition}@{Offset}]",
                        evt.EventId, result.Partition, result.Offset);
                }
                catch (ConsumeException ex)
                {
                    _logger.LogError(ex, "Consume error: {Reason}", ex.Error.Reason);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Unexpected error in consumer loop");
                }
            }

            consumer.Close();
        }, stoppingToken);
    }
}
