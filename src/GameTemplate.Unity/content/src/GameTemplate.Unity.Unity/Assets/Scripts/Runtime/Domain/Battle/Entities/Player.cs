using System;
using GameTemplate.RootNamespace.Domain.Battle.VO;

namespace GameTemplate.RootNamespace.Domain.Battle.Entities;

/// <summary>
/// A battle participant whose state is changed by services within the domain assembly.
/// </summary>
public sealed class Player(PlayerId id, string name, int maxHp) : IEquatable<Player>
{
    public readonly PlayerId Id = id;

    public readonly string Name = name;

    public int MaxHp { get; internal set; } =
        maxHp > 0 ? maxHp : throw new ArgumentOutOfRangeException(nameof(maxHp), maxHp, "Maximum HP must be at least 1.");

    public int CurrentHp { get; internal set; } = maxHp;

    public Player(string name, int maxHp) : this(new PlayerId(), name, maxHp)
    {
    }

    public bool Equals(Player? other) => other is not null && Id == other.Id;

    public override bool Equals(object? obj) => obj is Player other && Equals(other);

    public override int GetHashCode() => Id.GetHashCode();
}