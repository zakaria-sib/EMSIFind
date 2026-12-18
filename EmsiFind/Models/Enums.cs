namespace EmsiFind.Models;

/// <summary>Whether the poster lost the item or found it.</summary>
public enum ItemType
{
    Lost,
    Found
}

/// <summary>Life cycle of an item post.</summary>
public enum ItemStatus
{
    Open,
    ClaimPending,
    Returned,
    Closed
}

/// <summary>Life cycle of a claim on an item.</summary>
public enum ClaimStatus
{
    Pending,
    Accepted,
    Rejected
}
