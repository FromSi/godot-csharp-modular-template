using Game.Game.Common.Service;

namespace Game.Tests.Common.Service;

// A repeatable random for tests that play many steps (SplitMix64): the same seed gives the same rolls on every
// machine. Its whole state is one number, so a copy (Clone) goes on exactly like the original — a game saved and
// loaded mid-way can be checked against the one that went on. A single roll is simpler to mock (Moq).
public sealed class SeededRandom : IRandomGeneratorService
{
    private ulong _state;

    public SeededRandom(ulong seed)
    {
        _state = seed;
    }

    public int RandiRange(int from, int to)
    {
        var span = (ulong)((long)to - from + 1);

        return from + (int)(Next() % span);
    }

    public void SetSeed(ulong seed)
    {
        _state = seed;
    }

    // 0 ≤ x < 1.
    public double NextDouble()
    {
        return (Next() >> 11) * (1.0 / (1UL << 53));
    }

    public bool Chance(double probability)
    {
        return NextDouble() < probability;
    }

    public SeededRandom Clone()
    {
        return new SeededRandom(_state);
    }

    private ulong Next()
    {
        _state += 0x9E3779B97F4A7C15UL;
        var z = _state;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;

        return z ^ (z >> 31);
    }
}
