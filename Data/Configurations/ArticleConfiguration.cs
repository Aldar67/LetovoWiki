using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetovoWiki.Data.Configurations;

public class ArticleConfiguration : IEntityTypeConfiguration<Article>
{
    public void Configure(EntityTypeBuilder<Article> builder)
    {
        builder.ToTable("Articles", t => t.HasCheckConstraint("CK_Articles_Title_NotBlank", "length(trim(\"Title\")) > 0"));

        builder.Property(a => a.Title).HasMaxLength(200).IsRequired();
        builder.Property(a => a.Slug).HasMaxLength(220).IsRequired();
        builder.Property(a => a.Summary).HasMaxLength(500).IsRequired();
        builder.Property(a => a.Content).IsRequired(); // text без ограничения длины

        builder.HasIndex(a => a.Slug).IsUnique();
        builder.Property(a => a.ModerationNote).HasMaxLength(500);

        builder.HasIndex(a => new { a.Status, a.CreatedAt }); // лента опубликованных

        // Индексы по CategoryId и AuthorId EF создаёт сам для внешних ключей.
        builder.HasOne(a => a.Category).WithMany(c => c.Articles)
            .HasForeignKey(a => a.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.Author).WithMany(u => u.Articles)
            .HasForeignKey(a => a.AuthorId).OnDelete(DeleteBehavior.Restrict);
    }
}
