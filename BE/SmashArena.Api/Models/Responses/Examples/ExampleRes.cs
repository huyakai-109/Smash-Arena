namespace SmashArena.Api.Models.Responses.Examples
{
    public class ExampleRes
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
}
