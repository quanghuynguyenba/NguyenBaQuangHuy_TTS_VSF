namespace KB.Application.Maps;

public sealed class GoongCircuitBreaker(TimeProvider time)
{
    public static readonly TimeSpan AuthOpenDuration = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan QuotaOpenDuration = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan RateLimitedOpenDuration = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan TransientOpenDuration = TimeSpan.FromMinutes(3);
    public static readonly TimeSpan TransientWindow = TimeSpan.FromMinutes(2);
    public const int TransientThreshold = 3;

    private readonly object _gate = new();
    private DateTimeOffset? _openUntil;
    private string? _openReason;
    private bool _missingKey;
    private int _transientCount;
    private DateTimeOffset? _firstTransientAt;

    public bool IsOpen
    {
        get
        {
            lock (_gate)
            {
                if (_missingKey)
                {
                    return true;
                }

                if (_openUntil is null)
                {
                    return false;
                }

                if (time.GetUtcNow() >= _openUntil.Value)
                {
                    _openUntil = null;
                    _openReason = null;
                    return false;
                }

                return true;
            }
        }
    }

    public string? OpenReason
    {
        get
        {
            lock (_gate)
            {
                if (_missingKey)
                {
                    return "missing_key";
                }

                if (_openUntil is not null && time.GetUtcNow() >= _openUntil.Value)
                {
                    _openUntil = null;
                    _openReason = null;
                }

                return _openReason;
            }
        }
    }

    public void MarkMissingKey()
    {
        lock (_gate)
        {
            _missingKey = true;
            _openReason = "missing_key";
        }
    }

    public void RecordSuccess()
    {
        lock (_gate)
        {
            _transientCount = 0;
            _firstTransientAt = null;
            if (!_missingKey)
            {
                _openUntil = null;
                _openReason = null;
            }
        }
    }

    public string? RecordFailure(ProviderFailureKind kind)
    {
        lock (_gate)
        {
            if (_missingKey)
            {
                return null;
            }

            var now = time.GetUtcNow();
            var wasOpen = _openUntil is not null && now < _openUntil.Value;

            switch (kind)
            {
                case ProviderFailureKind.Auth:
                    _transientCount = 0;
                    _firstTransientAt = null;
                    _openUntil = now.Add(AuthOpenDuration);
                    _openReason = "auth";
                    return wasOpen ? null : _openReason;

                case ProviderFailureKind.Quota:
                    _transientCount = 0;
                    _firstTransientAt = null;
                    _openUntil = now.Add(QuotaOpenDuration);
                    _openReason = "quota";
                    return wasOpen ? null : _openReason;

                case ProviderFailureKind.RateLimited:
                    _transientCount = 0;
                    _firstTransientAt = null;
                    _openUntil = now.Add(RateLimitedOpenDuration);
                    _openReason = "rate_limited";
                    return wasOpen ? null : _openReason;

                case ProviderFailureKind.Transient:
                    if (_firstTransientAt is null || now - _firstTransientAt.Value > TransientWindow)
                    {
                        _firstTransientAt = now;
                        _transientCount = 1;
                    }
                    else
                    {
                        _transientCount++;
                    }

                    if (_transientCount >= TransientThreshold)
                    {
                        _transientCount = 0;
                        _firstTransientAt = null;
                        _openUntil = now.Add(TransientOpenDuration);
                        _openReason = "transient";
                        return wasOpen ? null : _openReason;
                    }

                    return null;

                case ProviderFailureKind.NotFound:
                case ProviderFailureKind.BadRequest:
                default:
                    return null;
            }
        }
    }
}
