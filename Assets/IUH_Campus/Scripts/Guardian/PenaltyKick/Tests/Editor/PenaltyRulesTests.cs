using NUnit.Framework;

namespace IUHCampus.Guardian.PenaltyKick.Tests
{
    public sealed class PenaltyRulesTests
    {
        [Test]
        public void ResolveShot_DetectsMissWideAndMissOver()
        {
            Assert.AreEqual(PenaltyOutcome.MissWide, PenaltyRules.ResolveShot(2.3f, 0.5f, 0f));
            Assert.AreEqual(PenaltyOutcome.MissOver, PenaltyRules.ResolveShot(0.5f, 0.96f, -1f));
        }

        [Test]
        public void ResolveShot_DetectsKeeperSaveAndGoal()
        {
            Assert.AreEqual(PenaltyOutcome.Saved, PenaltyRules.ResolveShot(0.2f, 0.6f, 0f));
            Assert.AreEqual(PenaltyOutcome.Goal, PenaltyRules.ResolveShot(1.4f, 0.6f, -1.0f));
        }

        [Test]
        public void Reward_AddsCleanSweepBonusAtFiveGoals()
        {
            Assert.AreEqual(3 * PenaltyRules.GoldPerGoal, PenaltyRules.Reward(3));
            Assert.AreEqual(5 * PenaltyRules.GoldPerGoal + PenaltyRules.CleanSweepBonus, PenaltyRules.Reward(5));
        }
    }
}
