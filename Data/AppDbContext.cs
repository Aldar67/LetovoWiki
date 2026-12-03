using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LetovoWiki.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Article> Articles => Set<Article>();
    public DbSet<SchoolEvent> Events => Set<SchoolEvent>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // таблицы Identity
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly); // наши конфигурации из Data/Configurations
    }
}
