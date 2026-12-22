using NUnit.Framework;

namespace Game.Tests.Common.Service;

[TestFixture]
public class SeededRandomTests
{
    private const ulong Seed = 20260101;
    private const int Rolls = 200;

    [Test]
    public void SameSeed_GivesTheSameRolls()
    {
        Assert.That(RollsOf(new SeededRandom(Seed)), Is.EqualTo(RollsOf(new SeededRandom(Seed))));
        Assert.That(RollsOf(new SeededRandom(Seed)), Is.Not.EqualTo(RollsOf(new SeededRandom(Seed + 1))));
    }

    [Test]
    public void SetSeed_StartsTheRollsOver()
    {
        var random = new SeededRandom(Seed);
        var first = RollsOf(random);

        random.SetSeed(Seed);

        Assert.That(RollsOf(random), Is.EqualTo(first));
    }

    [Test]
    public void Clone_GoesOnLikeTheOriginal()
    {
        var random = new SeededRandom(Seed);
        RollsOf(random);

        var copy = random.Clone();

        Assert.That(RollsOf(copy), Is.EqualTo(RollsOf(random)));
        Assert.That(copy.NextDouble(), Is.EqualTo(random.NextDouble()));
        Assert.That(copy.Chance(0.5), Is.EqualTo(random.Chance(0.5)));
    }

    [Test]
    public void Rolls_StayInsideTheirRange()
    {
        var random = new SeededRandom(Seed);

        Assert.That(Enumerable.Range(0, Rolls).Select(_ => random.RandiRange(-2, 3)), Is.All.InRange(-2, 3));
        Assert.That(Enumerable.Range(0, Rolls).Select(_ => random.RandiRange(7, 7)), Is.All.EqualTo(7));
        Assert.That(Enumerable.Range(0, Rolls).Select(_ => random.NextDouble()),
            Is.All.GreaterThanOrEqualTo(0).And.All.LessThan(1));
        Assert.That(random.RandiRange(int.MinValue, int.MaxValue), Is.InRange(int.MinValue, int.MaxValue));
    }

    [Test]
    public void Chance_NeverAtZeroAlwaysAtOne()
    {
        var random = new SeededRandom(Seed);

        Assert.That(Enumerable.Range(0, Rolls).Select(_ => random.Chance(0)), Is.All.False);
        Assert.That(Enumerable.Range(0, Rolls).Select(_ => random.Chance(1)), Is.All.True);
    }

    private static List<int> RollsOf(SeededRandom random)
    {
        return Enumerable.Range(0, Rolls).Select(_ => random.RandiRange(0, 999_999)).ToList();
    }
}
