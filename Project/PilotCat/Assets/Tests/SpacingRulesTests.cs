using System.Collections.Generic;
using NUnit.Framework;
using PilotCat.Core;

public class SpacingRulesTests
{
    static readonly List<float> NoTries = new List<float>();

    // Normal: the gap is the open space between the two dogs' reaches
    [Test]
    public void Gap_IsTheOpenSpaceBetweenDogs()
    {
        Assert.AreEqual(2f, SpacingRules.Gap(0f, 1f, 4f, 1f), 0.0001f);
        Assert.AreEqual(2f, SpacingRules.Gap(4f, 1f, 0f, 1f), 0.0001f, "same either way round");
        Assert.AreEqual(-2f, SpacingRules.Gap(0f, 1f, 0f, 1f), 0.0001f, "same height = overlapping");
    }

    // Normal: a spot that already has room is kept, so dogs stay spread out
    [Test]
    public void PickCenter_KeepsTheSpawnSpotWhenThereIsRoom()
    {
        float y;
        bool ok = SpacingRules.PickCenter(3f, -4.5f, 4.5f, 1f,
            new List<float> { -3f }, new List<float> { 1f }, 1.5f, NoTries, out y);
        Assert.IsTrue(ok);
        Assert.AreEqual(3f, y, 0.0001f);
    }

    // Normal: a spot that's too close moves somewhere with room
    [Test]
    public void PickCenter_MovesAwayFromACloseDog()
    {
        float y;
        bool ok = SpacingRules.PickCenter(0.5f, -4.5f, 4.5f, 1f,
            new List<float> { 0f }, new List<float> { 1f }, 1.5f, new List<float> { 0.5f, 0.9f }, out y);
        Assert.IsTrue(ok);
        Assert.AreEqual(3.6f, y, 0.0001f, "the 0.9 try lands at 3.6, which leaves 1.6 of room");
        Assert.IsTrue(SpacingRules.Gap(y, 1f, 0f, 1f) >= 1.5f);
    }

    // Boundary: exactly Min Gap counts as enough room
    [Test]
    public void PickCenter_ExactlyMinGapIsEnough()
    {
        float y;
        Assert.IsTrue(SpacingRules.PickCenter(3.5f, -4.5f, 4.5f, 1f,
            new List<float> { 0f }, new List<float> { 1f }, 1.5f, NoTries, out y));
        Assert.AreEqual(3.5f, y, 0.0001f);
    }

    // Boundary: with no room anywhere it says so, and gives the roomiest spot
    [Test]
    public void PickCenter_NoRoom_ReturnsFalseAndTheRoomiestSpot()
    {
        float y;
        bool ok = SpacingRules.PickCenter(0f, -2f, 2f, 1f,
            new List<float> { 0f }, new List<float> { 1f }, 3f, new List<float> { 0.5f }, out y);
        Assert.IsFalse(ok);
        Assert.AreEqual(2f, System.Math.Abs(y), 0.0001f, "an edge is the roomiest spot");
    }

    // Failure: no nearby dogs, empty lists or a backwards range don't break anything
    [Test]
    public void BadInput_IsSafe()
    {
        float y;
        Assert.IsTrue(SpacingRules.PickCenter(9f, -4.5f, 4.5f, 1f, new List<float>(), new List<float>(), 1.5f, null, out y));
        Assert.AreEqual(4.5f, y, 0.0001f, "kept on screen");

        Assert.IsTrue(SpacingRules.PickCenter(1f, -4.5f, 4.5f, 1f, null, null, 1.5f, null, out y));

        SpacingRules.PickCenter(0f, 3f, -3f, 1f, new List<float> { 0f }, new List<float> { 1f }, 1.5f, null, out y);
        Assert.AreEqual(0f, y, 0.0001f, "low above high = the middle");
    }
}