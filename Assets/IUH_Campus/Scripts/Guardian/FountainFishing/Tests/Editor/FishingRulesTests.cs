using NUnit.Framework;

namespace IUHCampus.Guardian.FountainFishing.Tests
{
    public sealed class FishingRulesTests
    {
        [Test]
        public void ZoneAt_MapsCenterToGreen_EdgesToRed()
        {
            Assert.AreEqual(CatchZone.Green, FishingRules.ZoneAt(0.5f));
            Assert.AreEqual(CatchZone.Orange, FishingRules.ZoneAt(0.30f));
            Assert.AreEqual(CatchZone.Orange, FishingRules.ZoneAt(0.70f));
            Assert.AreEqual(CatchZone.Red, FishingRules.ZoneAt(0.05f));
            Assert.AreEqual(CatchZone.Red, FishingRules.ZoneAt(0.95f));
        }

        [Test]
        public void EvaluateCatch_RedZone_ReturnsMiss()
        {
            var res = FishingRules.EvaluateCatch(0.05f, 42);
            Assert.IsFalse(res.Caught);
            Assert.AreEqual(0, res.Item.GoldReward);
        }

        [Test]
        public void EvaluateCatch_GreenAndOrange_ReturnValidRewards()
        {
            var green = FishingRules.EvaluateCatch(0.5f, 1);
            Assert.IsTrue(green.Caught);
            Assert.Greater(green.Item.GoldReward, 0);

            var orange = FishingRules.EvaluateCatch(0.28f, 4);
            Assert.IsTrue(orange.Caught);
            Assert.Greater(orange.Item.GoldReward, 0);
        }

        [Test]
        public void Collection_RoundTripsThroughSerialization()
        {
            var set = FishingRules.DeserializeCollection("koi_gold,mystery_box,koi_gold");
            Assert.AreEqual(2, set.Count);
            Assert.IsTrue(set.Contains("koi_gold"));
            Assert.IsTrue(set.Contains("mystery_box"));
            Assert.AreEqual("koi_gold,mystery_box", FishingRules.SerializeCollection(set));
        }
    }
}
