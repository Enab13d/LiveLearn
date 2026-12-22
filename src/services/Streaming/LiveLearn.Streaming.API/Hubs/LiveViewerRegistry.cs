using System.Collections.Concurrent;

namespace LiveLearn.Streaming.API.Hubs;


// The live sessions each connection on this instance has joined. Viewer counts are per instance: each instance
// pushes its own count to its own viewers.
public sealed class LiveViewerRegistry
{
    private readonly ConcurrentDictionary<(string ConnectionId, Guid SessionId), byte> _joined = new();

    public void Join(string connectionId, Guid sessionId) => _joined.TryAdd((connectionId, sessionId), 0);

    public void Leave(string connectionId, Guid sessionId) => _joined.TryRemove((connectionId, sessionId), out _);

    public bool HasJoined(string connectionId, Guid sessionId) => _joined.ContainsKey((connectionId, sessionId));

    public void RemoveConnection(string connectionId)
    {
        foreach (var key in _joined.Keys.Where(k => k.ConnectionId == connectionId))
            _joined.TryRemove(key, out _);
    }

    // After the session ends: no more viewer counts or messages for it.
    public void RemoveSession(Guid sessionId)
    {
        foreach (var key in _joined.Keys.Where(k => k.SessionId == sessionId))
            _joined.TryRemove(key, out _);
    }

    public IReadOnlyDictionary<Guid, int> CountViewers() =>
        _joined.Keys.GroupBy(k => k.SessionId).ToDictionary(g => g.Key, g => g.Count());
}
