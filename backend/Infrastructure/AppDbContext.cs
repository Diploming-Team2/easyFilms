using backend.Models;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace backend.Infrastructure
{
    public class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>, IDataProtectionKeyContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options) { }

        public DbSet<Episode> Episodes { get; set; } = default!;
        public DbSet<MediaItem> MediaItems { get; set; } = default!;
        public DbSet<Rating> Ratings { get; set; } = default!;
        public DbSet<Season> Seasons { get; set; } = default!;
        public DbSet<UserFavorite> UserFavorites { get; set; } = default!;
        public DbSet<UserWatchHistory> UserWatchHistories { get; set; } = default!;
        public DbSet<Genre> Genres { get; set; } = default!;
        public DbSet<Actor> Actors { get; set; } = default!;
        public DbSet<UserActorSubscription> UserActorSubscriptions { get; set; } = default!;
        public DbSet<DataProtectionKey> DataProtectionKeys { get; set; } = default!;
        public DbSet<Review> Reviews { get; set; }
        public DbSet<Subscription> Subscriptions { get; set; } = default!;
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // parent -> child  relationship
            modelBuilder.Entity<ApplicationUser>()
                .Property(u => u.Privilege)
                .HasConversion<string>();

            modelBuilder.Entity<MediaItem>()
                .Property(m => m.Type)
                .HasConversion<string>();

            modelBuilder.Entity<Subscription>()
                .HasKey(s => s.UserId);

            modelBuilder.Entity<Subscription>()
                .Property(s => s.Plan)
                .HasConversion<string>();

            modelBuilder.Entity<Subscription>()
                .HasOne(s => s.User)
                .WithOne()
                .HasForeignKey<Subscription>(s => s.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<MediaItem>()
                .HasMany(m => m.Seasons)
                .WithOne(s => s.MediaItem)
                .HasForeignKey(s => s.MediaItemId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<MediaItem>()
                .HasMany(m => m.Ratings)
                .WithOne(r => r.MediaItem)
                .HasForeignKey(r => r.MediaItemId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Rating>()
                .HasOne(r => r.ApplicationUser)
                .WithMany(u => u.Ratings)
                .HasForeignKey(r => r.ApplicationUserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Season>()
                .HasMany(s => s.Episodes)
                .WithOne(e => e.Season)
                .HasForeignKey(e => e.SeasonId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserFavorite>()
                .HasKey(uf => new { uf.UserId, uf.MediaItemId });

            modelBuilder.Entity<UserFavorite>()
                .HasOne(uf => uf.MediaItem)
                .WithMany()
                .HasForeignKey(uf => uf.MediaItemId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserFavorite>()
                .HasOne(uf => uf.User)
                .WithMany(u => u.Favorites)
                .HasForeignKey(uf => uf.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserWatchHistory>()
                .HasOne(wh => wh.MediaItem)
                .WithMany()
                .HasForeignKey(wh => wh.MediaItemId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserWatchHistory>()
                .HasOne(wh => wh.Episode)
                .WithMany()
                .HasForeignKey(wh => wh.EpisodeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserWatchHistory>()
                .HasOne(wh => wh.User)
                .WithMany(u => u.WatchHistory)
                .HasForeignKey(wh => wh.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserWatchHistory>()
                .ToTable(t =>
                t.HasCheckConstraint("CK_UserWatchHistory_MediaOrEpisode",
                "(\"MediaItemId\" IS NOT NULL AND \"EpisodeId\" IS NULL) " +
                "OR (\"MediaItemId\" IS NULL AND \"EpisodeId\" IS NOT NULL)"));

            modelBuilder.Entity<UserWatchHistory>()
                .HasIndex(wh => new { wh.UserId, wh.MediaItemId })
                .IsUnique()
                .HasFilter("\"MediaItemId\" IS NOT NULL");

            modelBuilder.Entity<UserWatchHistory>()
                .HasIndex(wh => new { wh.UserId, wh.EpisodeId })
                .IsUnique()
                .HasFilter("\"EpisodeId\" IS NOT NULL");

            modelBuilder.Entity<MediaItem>() //actor
                .HasMany(m => m.Actors)
                .WithMany(a => a.MediaItems)
                .UsingEntity(j => j.ToTable("MediaItemActors"));

            modelBuilder.Entity<Genre>(entity =>
            {
                entity.HasIndex(g => g.Name).IsUnique();
                entity.HasIndex(g => g.Slug).IsUnique();
            });

            modelBuilder.Entity<MediaItem>() //genre
                .HasMany(m => m.Genres)
                .WithMany(g => g.MediaItems)
                .UsingEntity(j => j.ToTable("MediaItemGenres"));

            modelBuilder.Entity<UserActorSubscription>()
                .HasKey(s => new { s.UserId, s.ActorId });

            modelBuilder.Entity<MediaItem>()
                .HasIndex(m => m.ExternalId)
                .IsUnique()
                .HasFilter("\"ExternalId\" IS NOT NULL");

            modelBuilder.Entity<Actor>()
                .HasIndex(a => a.ExternalId)
                .IsUnique()
                .HasFilter("\"ExternalId\" IS NOT NULL");
        }
    }
}
