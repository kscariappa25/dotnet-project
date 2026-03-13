using ConsumerApi.Models;
using System.Collections.Concurrent;

namespace ConsumerApi.Services;

public class EventStoreService
{
    private readonly ConcurrentQueue<ReceivedEvent> _events = new();
    private const int MaxEvents = 100;

    public void Add(ReceivedEvent evt)
    {
        _events.Enqueue(evt);
        // Keep only last 100 events in memory
        while (_events.Count > MaxEvents)
            _events.TryDequeue(out _);
    }

    public IEnumerable<ReceivedEvent> GetAll()    => _events.Reverse();
    public int Count                              => _events.Count;
}
