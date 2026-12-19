using EmsiFind.Models;
using EmsiFind.Services;
using EmsiFind.ViewModels;
using Microsoft.AspNetCore.Http;

namespace EmsiFind.Tests;

/// <summary>The item rules that change claims: closing and auto-closing.</summary>
public class ItemServiceTests : IDisposable
{
    private readonly TestDatabase database = new();

    public void Dispose() => database.Dispose();

    private ItemService NewItemService() => new(database.NewContext(), new NoImageStorage());

    [Fact]
    public async Task Closing_an_item_rejects_its_pending_claims()
    {
        var itemId = database.AddItem(ItemType.Found);
        var claimId = (await new ClaimService(database.NewContext())
            .CreateAsync(itemId, TestDatabase.Alice, "C'est à moi.", "Bleu")).Value;

        var result = await NewItemService().CloseAsync(itemId, TestDatabase.Poster, isAdmin: false);

        Assert.True(result.Succeeded);
        Assert.Equal(ItemStatus.Closed, database.ItemStatusOf(itemId));
        Assert.Equal(ClaimStatus.Rejected, database.ClaimStatusOf(claimId));
    }

    [Fact]
    public async Task Another_student_cannot_close_an_item_but_an_admin_can()
    {
        var itemId = database.AddItem(ItemType.Lost);

        var byStudent = await NewItemService().CloseAsync(itemId, TestDatabase.Bob, isAdmin: false);
        Assert.Equal(ServiceError.Forbidden, byStudent.Error);
        Assert.Equal(ItemStatus.Open, database.ItemStatusOf(itemId));

        var byAdmin = await NewItemService().CloseAsync(itemId, TestDatabase.Admin, isAdmin: true);
        Assert.True(byAdmin.Succeeded);
        Assert.Equal(ItemStatus.Closed, database.ItemStatusOf(itemId));
    }

    [Fact]
    public async Task Auto_close_closes_only_open_items_older_than_30_days()
    {
        var now = DateTime.UtcNow;
        var oldOpen = database.AddItem(ItemType.Lost, ItemStatus.Open, now.AddDays(-31));
        var recentOpen = database.AddItem(ItemType.Lost, ItemStatus.Open, now.AddDays(-29));
        var oldPending = database.AddItem(ItemType.Lost, ItemStatus.ClaimPending, now.AddDays(-40));
        var oldReturned = database.AddItem(ItemType.Found, ItemStatus.Returned, now.AddDays(-40));

        var closed = await NewItemService().AutoCloseExpiredAsync();

        Assert.Equal(1, closed);
        Assert.Equal(ItemStatus.Closed, database.ItemStatusOf(oldOpen));
        Assert.Equal(ItemStatus.Open, database.ItemStatusOf(recentOpen));
        Assert.Equal(ItemStatus.ClaimPending, database.ItemStatusOf(oldPending));
        Assert.Equal(ItemStatus.Returned, database.ItemStatusOf(oldReturned));
    }

    [Fact]
    public async Task Admin_editing_an_item_never_receives_the_expected_answer()
    {
        var itemId = database.AddItem(ItemType.Found);

        var forAdmin = await NewItemService().GetForEditAsync(itemId, TestDatabase.Admin, isAdmin: true);
        var forPoster = await NewItemService().GetForEditAsync(itemId, TestDatabase.Poster, isAdmin: false);

        Assert.Null(forAdmin.Value!.VerificationAnswer);
        Assert.False(forAdmin.Value.CanSeeAnswer);
        Assert.Equal("Bleu", forPoster.Value!.VerificationAnswer);
    }

    [Fact]
    public async Task Admin_edit_keeps_the_answer_and_poster_can_change_it()
    {
        var itemId = database.AddItem(ItemType.Found);
        ItemFormVm Form(string? answer) => new()
        {
            Id = itemId,
            Title = "Titre modifié",
            Description = "Description",
            CategoryId = database.CategoryId,
            LocationId = database.LocationId,
            DateOccurred = new DateOnly(2026, 12, 1),
            VerificationQuestion = "Quelle couleur ?",
            VerificationAnswer = answer
        };

        // Admin: posted answer ignored (field not shown to them), stored answer kept.
        Assert.True((await NewItemService().UpdateAsync(itemId, Form("Piraté"), TestDatabase.Admin, isAdmin: true)).Succeeded);
        Assert.Equal("Bleu", AnswerOf(itemId));

        // Poster: empty keeps the answer, a new value replaces it.
        Assert.True((await NewItemService().UpdateAsync(itemId, Form(""), TestDatabase.Poster, isAdmin: false)).Succeeded);
        Assert.Equal("Bleu", AnswerOf(itemId));
        Assert.True((await NewItemService().UpdateAsync(itemId, Form("Rouge"), TestDatabase.Poster, isAdmin: false)).Succeeded);
        Assert.Equal("Rouge", AnswerOf(itemId));
    }

    private string? AnswerOf(int itemId)
    {
        using var db = database.NewContext();
        return db.Items.Single(i => i.Id == itemId).VerificationAnswer;
    }

    /// <summary>These tests never upload a photo.</summary>
    private sealed class NoImageStorage : IImageStorageService
    {
        public Task<ServiceResult<string>> SaveAsync(IFormFile file, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public void Delete(string? relativePath) { }
    }
}
