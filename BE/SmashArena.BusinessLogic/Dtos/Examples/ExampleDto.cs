namespace SmashArena.BusinessLogic.Dtos.Examples
{
    public class ExampleDto
    {
        public long Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }

        public bool IsActive { get; set; }

        public string? AttachmentUrl { get; set; }

        public Guid Version { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        public DateTimeOffset UpdatedAt { get; set; }
    }

    public class ExampleSaveReqDto
    {
        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }

        public bool IsActive { get; set; }

        // Update only: the Version the client last read (optimistic concurrency).
        public Guid? Version { get; set; }
    }

    public class ExampleSearchDto : SmashArena.BusinessLogic.Dtos.Base.SearchDto
    {
        public bool? IsActive { get; set; }
    }
}
