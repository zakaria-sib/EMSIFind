using EmsiFind.Models;

namespace EmsiFind.Infrastructure;

/// <summary>French labels and Bootstrap badge classes for the enums, used by the views.</summary>
public static class DisplayText
{
    public static string Label(this ItemType type) => type switch
    {
        ItemType.Lost => "Perdu",
        ItemType.Found => "Trouvé",
        _ => type.ToString()
    };

    public static string BadgeClass(this ItemType type) => type switch
    {
        ItemType.Lost => "text-bg-danger",
        ItemType.Found => "text-bg-success",
        _ => "text-bg-secondary"
    };

    public static string Label(this ItemStatus status) => status switch
    {
        ItemStatus.Open => "Ouvert",
        ItemStatus.ClaimPending => "Réclamation en cours",
        ItemStatus.Returned => "Restitué",
        ItemStatus.Closed => "Clôturé",
        _ => status.ToString()
    };

    public static string BadgeClass(this ItemStatus status) => status switch
    {
        ItemStatus.Open => "text-bg-primary",
        ItemStatus.ClaimPending => "text-bg-warning",
        ItemStatus.Returned => "text-bg-success",
        ItemStatus.Closed => "text-bg-secondary",
        _ => "text-bg-secondary"
    };

    public static string Label(this ClaimStatus status) => status switch
    {
        ClaimStatus.Pending => "En attente",
        ClaimStatus.Accepted => "Acceptée",
        ClaimStatus.Rejected => "Refusée",
        _ => status.ToString()
    };

    public static string BadgeClass(this ClaimStatus status) => status switch
    {
        ClaimStatus.Pending => "text-bg-warning",
        ClaimStatus.Accepted => "text-bg-success",
        ClaimStatus.Rejected => "text-bg-secondary",
        _ => "text-bg-secondary"
    };

    /// <summary>"Yassine El Amrani" -> "Yassine" (the only part of a poster's name shown publicly).</summary>
    public static string FirstName(string fullName)
    {
        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 0 ? parts[0] : fullName;
    }

    /// <summary>App-relative path of an item photo, or the placeholder (use with Url.Content).</summary>
    public static string ImageUrl(string? imagePath) =>
        string.IsNullOrEmpty(imagePath) ? "~/img/placeholder.svg" : "~/" + imagePath;
}
