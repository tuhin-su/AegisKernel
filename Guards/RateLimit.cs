using AegisKernel.Core;

namespace AegisKernel.Guards;

public class RateLimit : BaseGuard
{
    private static readonly Dictionary<string, List<DateTime>> _requests = new();
    private readonly int _maxRequests;
    private readonly TimeSpan _timeWindow;

    public RateLimit(int maxRequests = 10, int windowSeconds = 60)
    {
        _maxRequests = maxRequests;
        _timeWindow = TimeSpan.FromSeconds(windowSeconds);
        ErrorMessage = $"Rate limit exceeded. Maximum {maxRequests} requests per {windowSeconds} seconds.";
    }

    public override Task<bool> Execute(ConnectionContext context, AegisCore core)
    {
        var key = context.UserId ?? context.ConnectionId;
        var now = DateTime.UtcNow;

        lock (_requests)
        {
            if (!_requests.ContainsKey(key))
            {
                _requests[key] = new List<DateTime>();
            }

            var userRequests = _requests[key];
            
            // Remove old requests outside the time window
            userRequests.RemoveAll(time => now - time > _timeWindow);

            // Check if limit exceeded
            if (userRequests.Count >= _maxRequests)
            {
                return Task.FromResult(false);
            }

            // Add current request
            userRequests.Add(now);
        }

        return Task.FromResult(true);
    }
}
