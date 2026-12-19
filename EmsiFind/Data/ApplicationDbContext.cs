using EmsiFind.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EmsiFind.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    private const int EnumMaxLength = 20;

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<Claim> Claims => Set<Claim>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity tables first, then our own configuration.
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(user =>
        {
            user.Property(u => u.FullName).IsRequired().HasMaxLength(100);
            user.Property(u => u.Filiere).HasMaxLength(20);
        });

        builder.Entity<Category>(category =>
        {
            category.Property(c => c.Name).IsRequired().HasMaxLength(50);
            category.HasIndex(c => c.Name).IsUnique();
        });

        builder.Entity<Location>(location =>
        {
            location.Property(l => l.Name).IsRequired().HasMaxLength(50);
            location.HasIndex(l => l.Name).IsUnique();
        });

        builder.Entity<Item>(item =>
        {
            item.Property(i => i.Title).IsRequired().HasMaxLength(100);
            item.Property(i => i.Description).IsRequired().HasMaxLength(1000);
            item.Property(i => i.Type).HasConversion<string>().HasMaxLength(EnumMaxLength);
            // Default "Open" comes from the C# property initializer.
            item.Property(i => i.Status).HasConversion<string>().HasMaxLength(EnumMaxLength);
            item.Property(i => i.ImagePath).HasMaxLength(260);
            item.Property(i => i.VerificationQuestion).HasMaxLength(200);
            item.Property(i => i.VerificationAnswer).HasMaxLength(200);

            item.HasOne(i => i.Category)
                .WithMany(c => c.Items)
                .HasForeignKey(i => i.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            item.HasOne(i => i.Location)
                .WithMany(l => l.Items)
                .HasForeignKey(i => i.LocationId)
                .OnDelete(DeleteBehavior.Restrict);

            item.HasOne(i => i.User)
                .WithMany(u => u.Items)
                .HasForeignKey(i => i.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            item.HasIndex(i => i.Status);
            item.HasIndex(i => i.Type);
            item.HasIndex(i => i.CreatedAt);
        });

        builder.Entity<Claim>(claim =>
        {
            claim.Property(c => c.Message).IsRequired().HasMaxLength(500);
            claim.Property(c => c.Answer).HasMaxLength(200);
            // Default "Pending" comes from the C# property initializer.
            claim.Property(c => c.Status).HasConversion<string>().HasMaxLength(EnumMaxLength);

            claim.HasOne(c => c.Item)
                .WithMany(i => i.Claims)
                .HasForeignKey(c => c.ItemId)
                .OnDelete(DeleteBehavior.Cascade);

            claim.HasOne(c => c.Claimant)
                .WithMany()
                .HasForeignKey(c => c.ClaimantId)
                .OnDelete(DeleteBehavior.Restrict);

            // Database-level guarantee: one Pending claim per student per item. Filtered, so a
            // student can claim again after a rejection. 'Pending' without N prefix: the same
            // filter must also work on SQLite (tests).
            claim.HasIndex(c => new { c.ItemId, c.ClaimantId })
                .IsUnique()
                .HasFilter("[Status] = 'Pending'")
                .HasDatabaseName("UX_Claims_ItemId_ClaimantId_Pending");

            // Kept explicitly: otherwise EF treats the index above as covering the ItemId foreign
            // key and drops IX_Claims_ItemId, but the filtered index only holds Pending rows.
            claim.HasIndex(c => c.ItemId);
        });
    }
}
