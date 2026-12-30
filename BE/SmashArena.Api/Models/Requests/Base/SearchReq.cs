using System.ComponentModel.DataAnnotations;
using SmashArena.Common.Constants;

namespace SmashArena.Api.Models.Requests.Base
{
    // Query-string paging and search, shared by every list endpoint.
    public class SearchReq
    {
        [Range(1, int.MaxValue)]
        public int PageNumber { get; set; } = GlobalConstants.PageConfig.Start;

        [Range(1, GlobalConstants.PageConfig.MaxLength)]
        public int PageSize { get; set; } = GlobalConstants.PageConfig.Length;

        [MaxLength(100)]
        public string? Keyword { get; set; }

        [MaxLength(50)]
        public string? SortColumn { get; set; }

        public bool Ascending { get; set; } = true;
    }
}
