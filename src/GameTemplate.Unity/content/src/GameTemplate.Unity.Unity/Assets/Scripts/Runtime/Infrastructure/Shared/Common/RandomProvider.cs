using NRandom;
using IRandom = GameTemplate.Unity.Domain.Common.Interfaces.IRandom;

namespace GameTemplate.Unity.Infrastructure.Shared.Common;

public sealed class RandomProvider(NRandom.IRandom random) : IRandom
{
    private readonly NRandom.IRandom _random = random;

    public int Next(int min, int max) => _random.NextInt(min, max);
}
