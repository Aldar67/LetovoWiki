using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetovoWiki.Data.Configurations;

public class SchoolEventConfiguration : IEntityTypeConfiguration<SchoolEvent>
{
    public void Configure(EntityTypeBuilder<SchoolEvent> builder)
    {
        builder.ToTable("Events", t => t.HasCheckConstraint("CK_Events_Title_NotBlank", "length(trim(\"Title\")) > 0"));

        builder.Property(e => e.Title).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Slug).HasMaxLength(220).IsRequired();
        builder.Property(e => e.Description).IsRequired();
        builder.Property(e => e.Location).HasMaxLength(200);
        builder.Property(e => e.EventDate).HasColumnType("date");
        builder.Property(e => e.ModerationNote).HasMaxLength(500);

        builder.HasIndex(e => e.Slug).IsUnique();
        builder.HasIndex(e => e.EventDate); // группировка по месяцам и сортировка

        builder.HasOne(e => e.Category).WithMany(c => c.Events)
            .HasForeignKey(e => e.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.Author).WithMany(u => u.Events)
            .HasForeignKey(e => e.AuthorId).OnDelete(DeleteBehavior.Restrict);
    }
}
