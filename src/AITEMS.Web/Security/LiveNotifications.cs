using System.Threading.Channels;
using AITEMS.Application.Abstractions;

namespace AITEMS.Web.Security;

/// <summary>
/// Keeps track of which employees have the application open, and wakes their browsers when a notification
/// is saved for them. It lives in this server's memory: with more than one server behind a load balancer it
/// would need a shared backplane; until then the bell's regular check still catches anything missed.
/// </summary>
public sealed class LiveNotifications : INotificationPusher
{
    private readonly Lock _gate = new();
    private readonly Dictionary<Guid, List<Channel<bool>>> _listeners = [];

    /// <summary>Starts listening for one employee. Dispose the result when the browser goes away.</summary>
    public Subscription Subscribe(Guid employeeId)
    {
        // Room for one waiting signal is enough: a signal only means "look again", so extra ones can be dropped.
        var channel = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });
        lock (_gate)
        {
            if (!_listeners.TryGetValue(employeeId, out var list)) _listeners[employeeId] = list = [];
            list.Add(channel);
        }
        return new Subscription(this, employeeId, channel);
    }

    public void Push(IReadOnlyCollection<Guid> recipientIds)
    {
        lock (_gate)
        {
            foreach (var id in recipientIds)
                if (_listeners.TryGetValue(id, out var list))
                    foreach (var channel in list) channel.Writer.TryWrite(true);
        }
    }

    private void Remove(Guid employeeId, Channel<bool> channel)
    {
        lock (_gate)
        {
            if (!_listeners.TryGetValue(employeeId, out var list)) return;
            list.Remove(channel);
            if (list.Count == 0) _listeners.Remove(employeeId);
        }
    }

    public sealed class Subscription(LiveNotifications owner, Guid employeeId, Channel<bool> channel) : IDisposable
    {
        public ChannelReader<bool> Signals => channel.Reader;
        public void Dispose() => owner.Remove(employeeId, channel);
    }
}
