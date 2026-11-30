using IUHCampus.Guardian.Basketball;
using NUnit.Framework;

public sealed class BasketballRulesTests
{
    [Test] public void Zones_GreenInTheMiddle_OrangeBeside_RedAtTheEnds()
    {
        Assert.AreEqual(ShotZone.Green, BasketballRules.ZoneAt(.5f, 0));
        Assert.AreEqual(ShotZone.Orange, BasketballRules.ZoneAt(.5f + .11f, 0));
        Assert.AreEqual(ShotZone.Orange, BasketballRules.ZoneAt(.5f - .11f, 0));
        Assert.AreEqual(ShotZone.Red, BasketballRules.ZoneAt(.05f, 0));
        Assert.AreEqual(ShotZone.Red, BasketballRules.ZoneAt(.95f, 0));
    }

    [Test] public void Difficulty_GreenShrinks_CursorSpeedsUp()
    {
        Assert.AreEqual(.20f, BasketballRules.GreenWidth(0), 1e-5f);
        Assert.AreEqual(.15f, BasketballRules.GreenWidth(2), 1e-5f);
        Assert.AreEqual(.08f, BasketballRules.GreenWidth(10), 1e-5f);
        Assert.AreEqual(.9f, BasketballRules.CursorSpeed(0), 1e-5f);
        Assert.AreEqual(1.2f, BasketballRules.CursorSpeed(2), 1e-5f);
        // After three baskets the old green edge (0.6) is orange.
        Assert.AreEqual(ShotZone.Orange, BasketballRules.ZoneAt(.5f + .09f, 3));
    }

    [Test] public void Cursor_SweepsZeroToOneAndBack()
    {
        Assert.AreEqual(0f, BasketballRules.Cursor(0f, 1f), 1e-5f);
        Assert.AreEqual(.5f, BasketballRules.Cursor(.25f, 1f), 1e-5f);
        Assert.AreEqual(1f, BasketballRules.Cursor(.5f, 1f), 1e-5f);
        Assert.AreEqual(.5f, BasketballRules.Cursor(.75f, 1f), 1e-5f);
        Assert.AreEqual(0f, BasketballRules.Cursor(1f, 1f), 1e-5f);
    }

    [Test] public void Resolve_GreenGreenScores_OrangeHitsTheRim_RedMisses()
    {
        Assert.AreEqual(ShotOutcome.Score, BasketballRules.Resolve(.5f, .5f, 0));
        Assert.AreEqual(ShotOutcome.RimOut, BasketballRules.Resolve(.38f, .5f, 0));
        Assert.AreEqual(ShotOutcome.RimOut, BasketballRules.Resolve(.5f, .62f, 0));
        Assert.AreEqual(ShotOutcome.MissLeft, BasketballRules.Resolve(.02f, .5f, 0));
        Assert.AreEqual(ShotOutcome.MissRight, BasketballRules.Resolve(.98f, .02f, 0));
        Assert.AreEqual(ShotOutcome.MissShort, BasketballRules.Resolve(.5f, .02f, 0));
        Assert.AreEqual(ShotOutcome.MissLong, BasketballRules.Resolve(.5f, .98f, 0));
    }

    [Test] public void Reward_FivePerBasket_PlusTenForFiveOfFive()
    {
        Assert.AreEqual(0, BasketballRules.Reward(0));
        Assert.AreEqual(15, BasketballRules.Reward(3));
        Assert.AreEqual(35, BasketballRules.Reward(5));
        Assert.AreEqual(5, BasketballRules.BallsPerRound);
    }
}
