using System.ComponentModel.DataAnnotations;

namespace EmsiFind.Models;

public class Location : INamedEntity
{
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    public ICollection<Item> Items { get; set; } = new List<Item>();
}
