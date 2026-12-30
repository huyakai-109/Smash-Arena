using SmashArena.Common.Constants;

namespace SmashArena.BusinessLogic.Dtos.Base
{
    public class SearchDto
    {
        public int PageNumber { get; set; } = GlobalConstants.PageConfig.Start;

        public int PageSize { get; set; } = GlobalConstants.PageConfig.Length;

        public string? Keyword { get; set; }

        public string? SortColumn { get; set; }

        public bool Ascending { get; set; } = true;
    }
}
