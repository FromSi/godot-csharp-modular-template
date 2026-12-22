using Game.Game.Common.Domain;
using System.Numerics;
using NUnit.Framework;

namespace Game.Tests.Common.Domain;

[TestFixture]
public class PopupPlacementTests
{
    private const float Gap = 8;
    private static readonly Rect Bounds = new(new Vector2(8, 8), new Vector2(784, 584));
    private static readonly Vector2 CardSize = new(200, 100);

    [Test]
    public void Beside_RoomOnTheRight_PutsTheCardRightOfTheAnchorTopsLevel()
    {
        var anchor = new Rect(new Vector2(100, 150), new Vector2(50, 40));

        Assert.That(PopupPlacement.Beside(anchor, CardSize, Bounds, Gap), Is.EqualTo(new Vector2(158, 150)));
    }

    [Test]
    public void Beside_NoRoomOnTheRight_PutsTheCardLeftOfTheAnchor()
    {
        var anchor = new Rect(new Vector2(600, 150), new Vector2(50, 40));

        Assert.That(PopupPlacement.Beside(anchor, CardSize, Bounds, Gap), Is.EqualTo(new Vector2(392, 150)));
    }

    [Test]
    public void Beside_TheCardEndsExactlyAtTheRightBound_StaysOnTheRight()
    {
        var anchor = new Rect(new Vector2(534, 150), new Vector2(50, 40));

        Assert.That(PopupPlacement.Beside(anchor, CardSize, Bounds, Gap), Is.EqualTo(new Vector2(592, 150)));
    }

    [Test]
    public void Beside_AnchorAtTheBottomEdge_MovesTheCardUpInsideTheBounds()
    {
        var anchor = new Rect(new Vector2(100, 570), new Vector2(50, 30));

        Assert.That(PopupPlacement.Beside(anchor, CardSize, Bounds, Gap), Is.EqualTo(new Vector2(158, 492)));
    }

    [Test]
    public void Beside_AnchorAtTheTopLeftCorner_KeepsTheCardInsideTheBounds()
    {
        var anchor = new Rect(new Vector2(0, 0), new Vector2(50, 30));

        Assert.That(PopupPlacement.Beside(anchor, CardSize, Bounds, Gap), Is.EqualTo(new Vector2(58, 8)));
    }

    [Test]
    public void Beside_NoRoomOnEitherSide_KeepsTheCardInsideTheBounds()
    {
        var anchor = new Rect(new Vector2(100, 150), new Vector2(600, 40));

        Assert.That(PopupPlacement.Beside(anchor, CardSize, Bounds, Gap), Is.EqualTo(new Vector2(8, 150)));
    }

    [Test]
    public void Beside_CardTallerThanTheBounds_StartsAtTheirTop()
    {
        var anchor = new Rect(new Vector2(100, 300), new Vector2(50, 40));

        var position = PopupPlacement.Beside(anchor, new Vector2(200, 900), Bounds, Gap);

        Assert.That(position, Is.EqualTo(new Vector2(158, 8)));
    }

    [Test]
    public void Inside_APositionAlreadyInside_IsKept()
    {
        Assert.That(PopupPlacement.Inside(new Vector2(300, 200), CardSize, Bounds), Is.EqualTo(new Vector2(300, 200)));
    }

    [Test]
    public void FitScale_CardThatFits_IsNotBlownUp()
    {
        Assert.That(PopupPlacement.FitScale(CardSize, Bounds.Size, 0.5f), Is.EqualTo(1f));
    }

    [Test]
    public void FitScale_CardTallerThanTheRoom_ShrinksToFitWhole()
    {
        Assert.That(PopupPlacement.FitScale(new Vector2(200, 730), Bounds.Size, 0.5f), Is.EqualTo(0.8f));
    }

    [Test]
    public void FitScale_TakesTheTighterSide()
    {
        Assert.That(PopupPlacement.FitScale(new Vector2(1568, 730), Bounds.Size, 0.25f), Is.EqualTo(0.5f));
    }

    [Test]
    public void FitScale_NeverGoesBelowTheSmallest()
    {
        Assert.That(PopupPlacement.FitScale(new Vector2(200, 5840), Bounds.Size, 0.5f), Is.EqualTo(0.5f));
    }

    [Test]
    public void FitScale_CardWithoutASize_IsNotScaled()
    {
        Assert.That(PopupPlacement.FitScale(Vector2.Zero, Bounds.Size, 0.5f), Is.EqualTo(1f));
    }
}
