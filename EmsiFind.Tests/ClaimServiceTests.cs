using EmsiFind.Models;
using EmsiFind.Services;

namespace EmsiFind.Tests;

public class ClaimServiceTests : IDisposable
{
    private readonly TestDatabase database = new();

    public void Dispose() => database.Dispose();

    /// <summary>A new service on a new DbContext for each call, like separate HTTP requests.</summary>
    private Task<ServiceResult<int>> Claim(int itemId, string userId, string? answer = "Bleu", string message = "C'est à moi.")
    {
        var db = database.NewContext();
        return new ClaimService(db).CreateAsync(itemId, userId, message, answer);
    }

    private Task<ServiceResult> Accept(int claimId, string userId) =>
        new ClaimService(database.NewContext()).AcceptAsync(claimId, userId);

    private Task<ServiceResult> Reject(int claimId, string userId) =>
        new ClaimService(database.NewContext()).RejectAsync(claimId, userId);

    // ----- the 5 required tests -----

    [Fact]
    public async Task Accept_marks_item_returned_and_rejects_the_other_pending_claims()
    {
        var itemId = database.AddItem(ItemType.Found);
        var alice = (await Claim(itemId, TestDatabase.Alice)).Value;
        var bob = (await Claim(itemId, TestDatabase.Bob)).Value;

        var result = await Accept(alice, TestDatabase.Poster);

        Assert.True(result.Succeeded);
        Assert.Equal(ClaimStatus.Accepted, database.ClaimStatusOf(alice));
        Assert.Equal(ClaimStatus.Rejected, database.ClaimStatusOf(bob));
        Assert.Equal(ItemStatus.Returned, database.ItemStatusOf(itemId));
    }

    [Fact]
    public async Task Reject_of_the_last_pending_claim_puts_the_item_back_to_open()
    {
        var itemId = database.AddItem(ItemType.Found);
        var alice = (await Claim(itemId, TestDatabase.Alice)).Value;
        var bob = (await Claim(itemId, TestDatabase.Bob)).Value;

        Assert.True((await Reject(alice, TestDatabase.Poster)).Succeeded);
        Assert.Equal(ItemStatus.ClaimPending, database.ItemStatusOf(itemId)); // Bob still pending

        Assert.True((await Reject(bob, TestDatabase.Poster)).Succeeded);
        Assert.Equal(ItemStatus.Open, database.ItemStatusOf(itemId));
        Assert.Equal(ClaimStatus.Rejected, database.ClaimStatusOf(bob));
    }

    [Fact]
    public async Task Cannot_claim_ones_own_item()
    {
        var itemId = database.AddItem(ItemType.Found);

        var result = await Claim(itemId, TestDatabase.Poster);

        Assert.Equal(ServiceError.Rule, result.Error);
        Assert.Equal(0, database.ClaimCount(itemId));
        Assert.Equal(ItemStatus.Open, database.ItemStatusOf(itemId));
    }

    [Fact]
    public async Task Only_one_pending_claim_per_user_per_item()
    {
        var itemId = database.AddItem(ItemType.Found);
        var first = await Claim(itemId, TestDatabase.Alice);

        var second = await Claim(itemId, TestDatabase.Alice);

        Assert.True(first.Succeeded);
        Assert.Equal(ServiceError.Rule, second.Error);
        Assert.Equal(1, database.ClaimCount(itemId));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Answer_is_required_on_found_items(string? answer)
    {
        var itemId = database.AddItem(ItemType.Found);

        var result = await Claim(itemId, TestDatabase.Alice, answer);

        Assert.Equal(ServiceError.Rule, result.Error);
        Assert.Equal(0, database.ClaimCount(itemId));
    }

    [Fact]
    public void Database_refuses_a_second_pending_claim_but_allows_pending_plus_rejected()
    {
        var itemId = database.AddItem(ItemType.Found);
        Claim NewClaim(ClaimStatus status) => new()
        {
            ItemId = itemId,
            ClaimantId = TestDatabase.Alice,
            Message = "Inséré directement, sans passer par ClaimService.",
            Answer = "Bleu",
            Status = status,
            CreatedAt = DateTime.UtcNow
        };

        using (var db = database.NewContext())
        {
            db.Claims.AddRange(NewClaim(ClaimStatus.Rejected), NewClaim(ClaimStatus.Pending));
            db.SaveChanges(); // a rejected + a pending claim: allowed (filtered index)
        }

        using (var db = database.NewContext())
        {
            db.Claims.Add(NewClaim(ClaimStatus.Pending));
            Assert.Throws<Microsoft.EntityFrameworkCore.DbUpdateException>(() => db.SaveChanges());
        }
        Assert.Equal(2, database.ClaimCount(itemId));
    }

    // ----- extra rules -----

    [Fact]
    public async Task Answer_is_not_required_on_lost_items()
    {
        var itemId = database.AddItem(ItemType.Lost);

        var result = await Claim(itemId, TestDatabase.Alice, answer: null);

        Assert.True(result.Succeeded);
        Assert.Equal(ItemStatus.ClaimPending, database.ItemStatusOf(itemId));
    }

    [Fact]
    public async Task User_can_claim_again_after_a_rejection()
    {
        var itemId = database.AddItem(ItemType.Found);
        var first = (await Claim(itemId, TestDatabase.Alice)).Value;
        await Reject(first, TestDatabase.Poster);

        var again = await Claim(itemId, TestDatabase.Alice);

        Assert.True(again.Succeeded);
    }

    [Theory]
    [InlineData(TestDatabase.Alice)]  // the claimant
    [InlineData(TestDatabase.Bob)]    // another student
    [InlineData(TestDatabase.Admin)]  // not even an admin: the poster only
    public async Task Only_the_poster_can_accept_or_reject(string userId)
    {
        var itemId = database.AddItem(ItemType.Found);
        var claimId = (await Claim(itemId, TestDatabase.Alice)).Value;

        Assert.Equal(ServiceError.Forbidden, (await Accept(claimId, userId)).Error);
        Assert.Equal(ServiceError.Forbidden, (await Reject(claimId, userId)).Error);
        Assert.Equal(ClaimStatus.Pending, database.ClaimStatusOf(claimId));
        Assert.Equal(ItemStatus.ClaimPending, database.ItemStatusOf(itemId));
    }

    [Theory]
    [InlineData(ItemStatus.Returned)]
    [InlineData(ItemStatus.Closed)]
    public async Task Cannot_claim_a_returned_or_closed_item(ItemStatus status)
    {
        var itemId = database.AddItem(ItemType.Found, status);

        var result = await Claim(itemId, TestDatabase.Alice);

        Assert.Equal(ServiceError.Rule, result.Error);
        Assert.Equal(0, database.ClaimCount(itemId));
    }

    [Fact]
    public async Task A_claim_already_decided_cannot_be_accepted_again()
    {
        var itemId = database.AddItem(ItemType.Found);
        var alice = (await Claim(itemId, TestDatabase.Alice)).Value;
        var bob = (await Claim(itemId, TestDatabase.Bob)).Value;
        await Accept(alice, TestDatabase.Poster);

        var result = await Accept(bob, TestDatabase.Poster); // Bob was rejected by the first accept

        Assert.False(result.Succeeded);
        Assert.Equal(ClaimStatus.Rejected, database.ClaimStatusOf(bob));
        Assert.Equal(ClaimStatus.Accepted, database.ClaimStatusOf(alice));
    }
}
