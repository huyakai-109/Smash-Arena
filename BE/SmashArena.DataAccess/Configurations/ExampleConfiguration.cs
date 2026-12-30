using SmashArena.Common.Constants;
using SmashArena.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SmashArena.DataAccess.Configurations
{
    // A soft-deletable entity needs IIsDeletedEntity, this query filter and its
    // line in MyDbContext.OnModelCreating. Column limits come from the same
    // constants the request models validate against.
    public class ExampleConfiguration : IEntityTypeConfiguration<Example>
    {
        public void Configure(EntityTypeBuilder<Example> builder)
        {
            builder.Property(e => e.Name).HasMaxLength(FieldLimits.Example.NameMaxLength).IsRequired();
            builder.Property(e => e.Description).HasMaxLength(FieldLimits.Example.DescriptionMaxLength);
            builder.Property(e => e.AttachmentFileName).HasMaxLength(FieldLimits.FileNameMaxLength);
            builder.HasIndex(e => e.Name);

            builder.HasQueryFilter(e => !e.IsDeleted);
        }
    }
}
