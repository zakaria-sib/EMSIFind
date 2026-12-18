using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace EmsiFind.Models;

public class ApplicationUser : IdentityUser
{
    [Required]
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Filiere { get; set; }

    public ICollection<Item> Items { get; set; } = new List<Item>();
}
