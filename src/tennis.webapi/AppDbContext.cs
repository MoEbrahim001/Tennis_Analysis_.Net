// File: tennis.webapi/AppDbContext.cs
using Microsoft.EntityFrameworkCore;
using Tennis.Domain;

namespace tennis.webapi
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<TennisSession> TennisSessions => Set<TennisSession>();

        protected override void OnModelCreating(ModelBuilder b)
        {
            var e = b.Entity<TennisSession>();
            e.ToTable("TennisSession", "dbo");
            e.HasIndex(x => x.JobId).IsUnique();
            e.Property(x => x.JobId).HasMaxLength(64).IsRequired();
            e.Property(x => x.Name).HasMaxLength(150);
            e.Property(x => x.RacketHand).HasMaxLength(16);
            e.Property(x => x.VideoPath).HasMaxLength(400);
            e.Property(x => x.CreatedAt).HasColumnType("date");
            e.Property(x => x.Status).HasColumnType("tinyint");
            e.Property(x => x.Error).HasColumnType("nvarchar(max)");
        }
    }
}
