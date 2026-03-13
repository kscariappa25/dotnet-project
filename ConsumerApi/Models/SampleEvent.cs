namespace ConsumerApi.Models;

public class SampleEvent
{
    public string   EventId   { get; set; } = string.Empty;
    public string   EventType { get; set; } = string.Empty;
    public string   Payload   { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string   Source    { get; set; } = string.Empty;
}

public class ReceivedEvent
{
    public string   EventId      { get; set; } = string.Empty;
    public string   EventType    { get; set; } = string.Empty;
    public string   Payload      { get; set; } = string.Empty;
    public DateTime Timestamp    { get; set; }
    public DateTime ReceivedAt   { get; set; } = DateTime.UtcNow;
    public int      Partition    { get; set; }
    public long     Offset       { get; set; }
}
