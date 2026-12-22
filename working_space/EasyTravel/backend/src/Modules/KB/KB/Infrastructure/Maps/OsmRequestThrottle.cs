namespace KB.Infrastructure.Maps;

public sealed class OsmRequestThrottle(TimeProvider time)
{
    public static readonly TimeSpan MinInterval = TimeSpan.FromSeconds(1);

    private readonly object _gate = new();
    private DateTimeOffset _nextAvailableAt = DateTimeOffset.MinValue;

    public async Task<bool> TryAcquireAsync(TimeSpan maxWait, CancellationToken ct)
    {
        TimeSpan waitDuration;
        lock (_gate)
        {
            var now = time.GetUtcNow();
            if (now >= _nextAvailableAt)
            {
                _nextAvailableAt = now.Add(MinInterval);
                return true;
            }

            waitDuration = _nextAvailableAt - now;
            if (waitDuration > maxWait)
            {
                return false;
            }

            _nextAvailableAt = _nextAvailableAt.Add(MinInterval);
        }

        if (waitDuration > TimeSpan.Zero)
        {
            await Task.Delay(waitDuration, time, ct);
        }

        return true;
    }
}
