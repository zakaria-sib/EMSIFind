namespace EmsiFind.Models;

/// <summary>
/// Reference data with just an Id and a unique Name (Category, Location), so the admin
/// pages can manage both with the same code. No effect on the database schema.
/// </summary>
public interface INamedEntity
{
    int Id { get; }
    string Name { get; set; }
}
