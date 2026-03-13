namespace ProducerApi.Models;

public class SampleEvent
{
    public string EventId      { get; set; } = Guid.NewGuid().ToString();
    public string EventType    { get; set; } = "SampleEvent";
    public string Payload      { get; set; } = string.Empty;
    public DateTime Timestamp  { get; set; } = DateTime.UtcNow;
    public string Source       { get; set; } = "producer-api";
}

public class PublishRequest
{
    public string EventType { get; set; } = "SampleEvent";
    public string Payload   { get; set; } = string.Empty;
}
