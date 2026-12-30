using System.ComponentModel.DataAnnotations;
using SmashArena.Common.Constants;

namespace SmashArena.Api.Models.Requests.Examples
{
    // Shape validation lives here (declarative); business rules (unique name,
    // existence, concurrency) live in ExampleService.
    public class ExampleSaveReq
    {
        [Required]
        [MaxLength(FieldLimits.Example.NameMaxLength)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(FieldLimits.Example.DescriptionMaxLength)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        // Update only: the Version from the last read; a stale one returns Example.Update.Conflict.
        public Guid? Version { get; set; }
    }
}
