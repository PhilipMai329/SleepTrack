using Sleeptrack.Repositories;

namespace Sleeptrack.Tests.Infrastructure;

/// <summary>Pagination en mémoire.</summary>
public static class InMemoryPaging
{
    public static PagedList<T> ToPage<T>(this IEnumerable<T> sorted, PageRequest page)
    {
        var all = sorted.ToList();
        return new PagedList<T>(all.Skip(page.Skip).Take(page.PageSize).ToList(), all.Count);
    }

    public static bool ContainsText(this string? value, string? text) =>
        string.IsNullOrWhiteSpace(text) || (value ?? "").Contains(text.Trim(), StringComparison.OrdinalIgnoreCase);

    public static bool InDays(this DateTime value, DateOnly? from, DateOnly? to) =>
        (from == null || value >= UtcDay.Start(from.Value)) && (to == null || value < UtcDay.EndExclusive(to.Value));
}
