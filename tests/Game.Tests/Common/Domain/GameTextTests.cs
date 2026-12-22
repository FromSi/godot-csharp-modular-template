using Game.Game.Common.Domain;
using NUnit.Framework;

namespace Game.Tests.Common.Domain;

[TestFixture]
public class GameTextTests
{
    [Test]
    public void Equals_ComparesTheTemplateAndEveryValue()
    {
        Assert.That(new GameText("Sold for {0}", "$1.50"), Is.EqualTo(new GameText("Sold for {0}", "$1.50")));
        Assert.That(new GameText("Level {0}", 3), Is.EqualTo(new GameText("Level {0}", 3)));
        Assert.That(new GameText("Level {0}", 3), Is.Not.EqualTo(new GameText("Level {0}", 4)));
        Assert.That(new GameText("Level {0}", 3), Is.Not.EqualTo(new GameText("Lv. {0}", 3)));
        Assert.That(new GameText("New item: {0}!", new GameText("Blue {0}", "key")),
            Is.EqualTo(new GameText("New item: {0}!", new GameText("Blue {0}", "key"))));
    }

    [Test]
    public void Empty_IsATemplateWithoutText()
    {
        Assert.That(GameText.Empty.IsEmpty, Is.True);
        Assert.That(new GameText("").IsEmpty, Is.True);
        Assert.That(new GameText("Saved").IsEmpty, Is.False);
    }

    [Test]
    public void Args_AreNeverNull()
    {
        Assert.That(new GameText("Sold to {0}", null!).Args, Is.Empty);
    }

    [Test]
    public void ToString_FillsTheEnglishTemplate()
    {
        Assert.That(new GameText("Level {0} reached", 4).ToString(), Is.EqualTo("Level 4 reached"));
        Assert.That(new GameText("Saved").ToString(), Is.EqualTo("Saved"));
    }
}
