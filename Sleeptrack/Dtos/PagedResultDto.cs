namespace Sleeptrack.Dtos
{
    /// <summary>Une page d'une liste.</summary>
    public class PagedResultDto<T>
    {
        public List<T> Items { get; set; } = [];

        public int Page { get; set; }

        public int PageSize { get; set; }

        public long TotalCount { get; set; }
    }
}
