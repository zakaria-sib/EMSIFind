using System.ComponentModel.DataAnnotations;
using EmsiFind.Infrastructure;
using EmsiFind.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EmsiFind.ViewModels.Admin;

/// <summary>One category or location in the admin list, with how many items use it.</summary>
public class ReferenceRowVm
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int ItemCount { get; set; }
}

/// <summary>Admin list page of categories or locations.</summary>
public class ReferenceListVm
{
    public ReferenceKind Kind { get; set; }
    public ReferenceText Text => ReferenceText.For(Kind);
    public List<ReferenceRowVm> Rows { get; set; } = [];
}

/// <summary>Create / Edit form of a category or location.</summary>
public class ReferenceFormVm
{
    /// <summary>0 on Create.</summary>
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(50, ErrorMessage = "Le nom ne doit pas dépasser {1} caractères.")]
    [Display(Name = "Nom")]
    public string Name { get; set; } = string.Empty;

    [BindNever]
    public ReferenceKind Kind { get; set; }

    public ReferenceText Text => ReferenceText.For(Kind);
    public bool IsEdit => Id != 0;
}

/// <summary>Delete confirmation page: deletion is refused while items use it.</summary>
public class ReferenceDeleteVm
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int ItemCount { get; set; }
    public ReferenceKind Kind { get; set; }

    public ReferenceText Text => ReferenceText.For(Kind);
    public bool CanDelete => ItemCount == 0;
}
