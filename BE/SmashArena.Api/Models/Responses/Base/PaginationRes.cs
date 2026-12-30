namespace SmashArena.Api.Models.Responses.Base
{
    public class PaginationRes
    {
        public int PageNumber { get; set; }

        public int PageSize { get; set; }

        public int TotalPages { get; set; }

        public int TotalItems { get; set; }

        public int CurrentCount { get; set; }
    }
}
