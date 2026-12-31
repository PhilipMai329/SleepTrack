using System.ComponentModel.DataAnnotations;
using Sleeptrack.Models;
using Sleeptrack.Repositories;

namespace Sleeptrack.Dtos
{
    /// <summary>Paramètres de pagination et de filtres des listes.</summary>
    public class PageQueryDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Pagination_Page_Min")]
        public int Page { get; set; } = 1;

        [Range(1, PageRequest.MaxPageSize, ErrorMessage = "Pagination_PageSize_Range")]
        public int PageSize { get; set; } = PageRequest.DefaultPageSize;

        public PageRequest ToPageRequest() => new(Page, PageSize);
    }

    public class DateRangePageQueryDto : PageQueryDto
    {
        public DateOnly? From { get; set; }

        public DateOnly? To { get; set; }
    }

    public class OrderPageQueryDto : PageQueryDto
    {
        public OrderStatus? Status { get; set; }
    }

    public class CreditPageQueryDto : PageQueryDto
    {
        public CreditTransactionType? Type { get; set; }
    }

    public class ArticlePageQueryDto : PageQueryDto
    {
        public ArticleType? Type { get; set; }

        [StringLength(200, ErrorMessage = "Pagination_Search_MaxLength")]
        public string? Title { get; set; }

        [StringLength(100, ErrorMessage = "Pagination_Search_MaxLength")]
        public string? Tag { get; set; }
    }

    public class AdminArticlePageQueryDto : PageQueryDto
    {
        public ArticleType? Type { get; set; }

        [StringLength(200, ErrorMessage = "Pagination_Search_MaxLength")]
        public string? Title { get; set; }

        public ArticleVisibility? Status { get; set; }
    }

    public class EquipmentPageQueryDto : PageQueryDto
    {
        [StringLength(200, ErrorMessage = "Pagination_Search_MaxLength")]
        public string? Name { get; set; }
    }

    public class AdminUserPageQueryDto : PageQueryDto
    {
        [StringLength(256, ErrorMessage = "Pagination_Search_MaxLength")]
        public string? Email { get; set; }

        public string? Role { get; set; }

        public bool? Locked { get; set; }
    }

    public class AdminTransactionPageQueryDto : DateRangePageQueryDto
    {
        public string? UserId { get; set; }

        public CreditTransactionType? Type { get; set; }
    }

    public class AdminReportPageQueryDto : DateRangePageQueryDto
    {
        public string? UserId { get; set; }
    }
}
