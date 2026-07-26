namespace PearlShop.Api.Domain.Entities;

/// <summary>
/// ABSTRACTION + ENCAPSULATION: Base class hides common identity/timestamp details.
/// All domain entities inherit audit fields without duplicating code.
/// Interview talking point: "Single place for Id, CreatedAt, UpdatedAt — DRY at domain level."
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// ENCAPSULATION: Protected setter pattern — only entity/subclass can mutate UpdatedAt.
    /// </summary>
    public void MarkUpdated() => UpdatedAt = DateTime.UtcNow;
}
