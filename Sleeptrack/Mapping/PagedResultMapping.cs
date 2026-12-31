using Sleeptrack.Dtos;
using Sleeptrack.Repositories;

namespace Sleeptrack.Mapping
{
    /// <summary>Conversion d'une page de résultats.</summary>
    public static class PagedResultMapping
    {
        public static PagedResultDto<TDto> ToDto<TModel, TDto>(this PagedList<TModel> list, PageRequest page,
            Func<TModel, TDto> convert)
        {
            return new PagedResultDto<TDto>
            {
                Items = list.Items.Select(convert).ToList(),
                Page = page.Page,
                PageSize = page.PageSize,
                TotalCount = list.TotalCount
            };
        }
    }
}
