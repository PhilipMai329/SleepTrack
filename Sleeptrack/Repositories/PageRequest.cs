namespace Sleeptrack.Repositories
{
    /// <summary>Page demandée à un repository.</summary>
    public sealed record PageRequest(int Page, int PageSize)
    {
        public const int DefaultPageSize = 20;
        public const int MaxPageSize = 100;

        public int Skip => (Page - 1) * PageSize;
    }

    public sealed record PagedList<T>(List<T> Items, long TotalCount);

    public static class UtcDay
    {
        public static DateTime Start(DateOnly day) => day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        public static DateTime EndExclusive(DateOnly day) => Start(day.AddDays(1));
    }
}
