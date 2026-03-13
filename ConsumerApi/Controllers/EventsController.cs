using Microsoft.AspNetCore.Mvc;
using ConsumerApi.Services;

namespace ConsumerApi.Controllers;

[ApiController]
[Route("consumer/[controller]")]
public class EventsController : ControllerBase
{
    private readonly EventStoreService _store;

    public EventsController(EventStoreService store) => _store = store;

    /// <summary>Get all received events (last 100)</summary>
    [HttpGet]
    public IActionResult GetEvents() => Ok(new
    {
        count  = _store.Count,
        events = _store.GetAll()
    });

    /// <summary>Health check</summary>
    [HttpGet("/consumer/status")]
    public IActionResult Status() => Ok(new
    {
        service   = "consumer-api",
        status    = "healthy",
        received  = _store.Count,
        timestamp = DateTime.UtcNow
    });
}
