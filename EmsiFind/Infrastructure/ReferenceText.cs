using EmsiFind.Models;

namespace EmsiFind.Infrastructure;

/// <summary>
/// French wording for the admin reference pages. "Catégorie" is feminine and "lieu" masculine,
/// so the sentences differ (Cette catégorie ... supprimée / Ce lieu ... supprimé).
/// </summary>
public sealed record ReferenceText(
    string Singular,      // Catégorie / Lieu
    string Plural,        // Catégories / Lieux
    string NewOne,        // Nouvelle catégorie / Nouveau lieu
    string This,          // Cette catégorie / Ce lieu
    string Pronoun,       // elle / il
    string Feminine)      // "e" / "" : agreement of the past participle (créée / créé)
{
    public static ReferenceText For(ReferenceKind kind) => kind switch
    {
        ReferenceKind.Category => new("Catégorie", "Catégories", "Nouvelle catégorie", "Cette catégorie", "elle", "e"),
        ReferenceKind.Location => new("Lieu", "Lieux", "Nouveau lieu", "Ce lieu", "il", ""),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    public string Created => $"{This} a été créé{Feminine}.";
    public string Updated => $"{This} a été modifié{Feminine}.";
    public string Deleted => $"{This} a été supprimé{Feminine}.";
    public string NotFound => $"{This} n'existe pas (ou plus).";
    public string Duplicate => $"Ce nom existe déjà dans la liste des {Plural.ToLowerInvariant()}.";

    public string InUse(int itemCount) =>
        $"{This} est utilisé{Feminine} par {itemCount} objet{(itemCount > 1 ? "s" : "")} : " +
        $"{Pronoun} ne peut pas être supprimé{Feminine}.";
}
