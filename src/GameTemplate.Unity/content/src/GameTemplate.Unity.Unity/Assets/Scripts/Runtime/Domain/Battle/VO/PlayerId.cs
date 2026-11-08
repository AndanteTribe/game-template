using System;

namespace GameTemplate.Unity.Domain.Battle.VO;

/// <summary>
/// Identifies a player by value, without mixing player IDs with other identifiers.
/// </summary>
public readonly record struct PlayerId(Guid Value)
{
    public PlayerId() : this(Guid.CreateVersion7())
    {
    }
}
