using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using SmashArena.DataAccess.IEntities;

namespace SmashArena.DataAccess.Entities
{
    // Sample entity: audited (BaseEntity), soft-deletable, optimistic concurrency.
    // Copy its shape for a new entity, then delete it when the project no longer needs it.
    [Table("Examples")]
    public class Example : BaseEntity, IIsDeletedEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        public string Name { get; set; }

        public string Description { get; set; }

        public bool IsActive { get; set; }

        // Public-bucket object name of an uploaded attachment (see POST examples/{id}/attachment).
        public string AttachmentFileName { get; set; }

        [ConcurrencyCheck]
        public Guid Version { get; set; }

        public bool IsDeleted { get; set; }
    }
}
