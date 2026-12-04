using NUnit.Framework;

namespace IUHCampus.Guardian.FestivalBooth.Tests
{
    public sealed class FestivalBoothRulesTests
    {
        [Test]
        public void Cursor_StaysWithinZeroAndOne()
        {
            for (int i = 0; i <= 20; i++)
            {
                float t = FestivalBoothRules.Cursor(i * 0.13f, FestivalBoothRules.AimSweepSpeed);
                Assert.That(t, Is.InRange(0f, 1f));
            }
        }

        [Test]
        public void AimAngleDegrees_IsSymmetricAroundZero()
        {
            Assert.AreEqual(0f, FestivalBoothRules.AimAngleDegrees(0.5f), 0.001f);
            Assert.AreEqual(-FestivalBoothRules.MaxAimAngleDeg, FestivalBoothRules.AimAngleDegrees(0f), 0.001f);
            Assert.AreEqual(FestivalBoothRules.MaxAimAngleDeg, FestivalBoothRules.AimAngleDegrees(1f), 0.001f);
        }

        [Test]
        public void ThrowSpeed_IncreasesMonotonicallyWithPower()
        {
            float low = FestivalBoothRules.ThrowSpeed(0f);
            float mid = FestivalBoothRules.ThrowSpeed(0.5f);
            float high = FestivalBoothRules.ThrowSpeed(1f);

            Assert.AreEqual(FestivalBoothRules.MinThrowSpeed, low, 0.001f);
            Assert.AreEqual(FestivalBoothRules.MaxThrowSpeed, high, 0.001f);
            Assert.Greater(mid, low);
            Assert.Greater(high, mid);
        }

        [Test]
        public void TargetOffsetX_StaysWithinAmplitude()
        {
            const float amplitude = 1.2f;
            for (int i = 0; i <= 25; i++)
            {
                float x = FestivalBoothRules.TargetOffsetX(i * 0.17f, amplitude, 0.35f);
                Assert.That(x, Is.InRange(-amplitude, amplitude));
            }
        }

        [Test]
        public void EvaluateRound_PartialKnockdown_AwardsPerCanOnly()
        {
            var summary = FestivalBoothRules.EvaluateRound(4, 5);
            Assert.IsFalse(summary.IsCleared);
            Assert.IsFalse(summary.IsJackpot);
            Assert.AreEqual(4 * FestivalBoothRules.GoldPerCan, summary.GoldReward);
        }

        [Test]
        public void EvaluateRound_ClearedInMultipleThrows_AddsClearBonus()
        {
            var summary = FestivalBoothRules.EvaluateRound(6, 3);
            Assert.IsTrue(summary.IsCleared);
            Assert.IsFalse(summary.IsJackpot);
            Assert.AreEqual(6 * FestivalBoothRules.GoldPerCan + FestivalBoothRules.ClearBonus, summary.GoldReward);
        }

        [Test]
        public void EvaluateRound_ClearedOnFirstThrow_AwardsJackpot()
        {
            var summary = FestivalBoothRules.EvaluateRound(6, 1);
            Assert.IsTrue(summary.IsCleared);
            Assert.IsTrue(summary.IsJackpot);
            int expected = 6 * FestivalBoothRules.GoldPerCan
                + FestivalBoothRules.ClearBonus
                + FestivalBoothRules.JackpotBonus;
            Assert.AreEqual(expected, summary.GoldReward);
        }
    }
}
