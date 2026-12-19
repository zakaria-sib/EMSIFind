using EmsiFind.Data;
using EmsiFind.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EmsiFind.Tests;

/// <summary>
/// One SQLite in-memory database per test. The connection stays open for the whole test
/// (an in-memory SQLite database disappears when its last connection closes). Each call to
/// NewContext() gives a fresh DbContext on that database, like a new HTTP request.
/// </summary>
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection connection;
    private readonly DbContextOptions<ApplicationDbContext> options;

    public const string Poster = "user-poster";
    public const string Alice = "user-alice";
    public const string Bob = "user-bob";
    public const string Admin = "user-admin";

    public int CategoryId { get; private set; }
    public int LocationId { get; private set; }

    public TestDatabase()
    {
        connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;

        using var db = NewContext();
        db.Database.EnsureCreated();

        foreach (var (id, name) in new[] { (Poster, "Poster Test"), (Alice, "Alice Test"), (Bob, "Bob Test"), (Admin, "Admin Test") })
        {
            db.Users.Add(new ApplicationUser
            {
                Id = id,
                UserName = $"{id}@emsi-edu.ma",
                Email = $"{id}@emsi-edu.ma",
                FullName = name
            });
        }
        var category = new Category { Name = "Électronique" };
        var location = new Location { Name = "Cafétéria" };
        db.AddRange(category, location);
        db.SaveChanges();
        CategoryId = category.Id;
        LocationId = location.Id;
    }

    public ApplicationDbContext NewContext() => new(options);

    /// <summary>Adds an item posted by <see cref="Poster"/> and returns its id.</summary>
    public int AddItem(ItemType type, ItemStatus status = ItemStatus.Open, DateTime? createdAtUtc = null)
    {
        using var db = NewContext();
        var item = new Item
        {
            Title = "Objet de test",
            Description = "Description",
            Type = type,
            Status = status,
            CategoryId = CategoryId,
            LocationId = LocationId,
            DateOccurred = new DateOnly(2026, 12, 1),
            VerificationQuestion = type == ItemType.Found ? "Quelle couleur ?" : null,
            VerificationAnswer = type == ItemType.Found ? "Bleu" : null,
            CreatedAt = createdAtUtc ?? DateTime.UtcNow,
            UserId = Poster
        };
        db.Items.Add(item);
        db.SaveChanges();
        return item.Id;
    }

    public ItemStatus ItemStatusOf(int itemId)
    {
        using var db = NewContext();
        return db.Items.AsNoTracking().Single(i => i.Id == itemId).Status;
    }

    public ClaimStatus ClaimStatusOf(int claimId)
    {
        using var db = NewContext();
        return db.Claims.AsNoTracking().Single(c => c.Id == claimId).Status;
    }

    public int ClaimCount(int itemId)
    {
        using var db = NewContext();
        return db.Claims.Count(c => c.ItemId == itemId);
    }

    public void Dispose() => connection.Dispose();
}
