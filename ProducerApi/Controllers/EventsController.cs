using Microsoft.AspNetCore.Mvc;
using ProducerApi.Models;
using ProducerApi.Services;

namespace ProducerApi.Controllers;

[ApiController]
[Route("producer/[controller]")]
public class EventsController : ControllerBase
{
    private readonly KafkaProducerService _producer;
    private readonly ILogger<EventsController> _logger;

    public EventsController(KafkaProducerService producer, ILogger<EventsController> logger)
    {
        _producer = producer;
        _logger   = logger;
    }

    /// <summary>Publish a new event to Kafka</summary>
    [HttpPost("publish")]
    public async Task<IActionResult> Publish([FromBody] PublishRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Payload))
            return BadRequest(new { error = "Payload is required" });

        var evt = new SampleEvent
        {
            EventType = request.EventType,
            Payload   = request.Payload
        };

        try
        {
            var offset = await _producer.PublishAsync(evt);
            return Ok(new
            {
                eventId   = evt.EventId,
                topic     = "sample-events",
                offset    = offset,
                timestamp = evt.Timestamp
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error publishing event");
            return StatusCode(500, new { error = "Failed to publish event", detail = ex.Message });
        }
    }

    /// <summary>Health check endpoint</summary>
    [HttpGet("status")]
    public IActionResult Status() => Ok(new
    {
        service   = "producer-api",
        status    = "healthy",
        timestamp = DateTime.UtcNow
    });
}
