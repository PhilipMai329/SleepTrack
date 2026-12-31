using System.Net;
using System.Threading.RateLimiting;

namespace Sleeptrack.Services
{
    /// <summary>Limite de questions à l'assistant.</summary>
    public sealed class AssistantQuestionLimiter : IDisposable
    {
        private readonly PartitionedRateLimiter<string> _limiter;

        public AssistantQuestionLimiter(IConfiguration configuration)
        {
            QuestionsPerHour = Math.Clamp(configuration.GetValue("Assistant:QuestionsPerHour", 10), 1, 100);
            _limiter = PartitionedRateLimiter.Create<string, string>(key =>
                RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = QuestionsPerHour,
                    Window = TimeSpan.FromHours(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));
        }

        public int QuestionsPerHour { get; }

        public static string PartitionKey(string? userId, IPAddress? address)
        {
            return userId != null ? "user:" + userId : "ip:" + (address?.ToString() ?? "inconnue");
        }

        public TimeSpan? TryAcquire(string partitionKey)
        {
            using var lease = _limiter.AttemptAcquire(partitionKey);
            if (lease.IsAcquired)
            {
                return null;
            }

            return lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter) ? retryAfter : TimeSpan.FromHours(1);
        }

        public void Dispose() => _limiter.Dispose();
    }
}
