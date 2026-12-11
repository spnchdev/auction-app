namespace BuildingBlocks.Domain;

/// <summary>
/// Base class for all domain entities with a GUID primary key.
/// </summary>
public abstract class Entity
{
    public Guid Id { get; protected set; }
}
