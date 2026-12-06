using NUnit.Framework;

namespace IUHCampus.Guardian.FestivalBooth.Tests
{
    public sealed class FestivalBoothRulesTests
    {
        [Test]
        public void Plushies_HasFifteenDistinctEntries()
        {
            Assert.AreEqual(15, FestivalBoothRules.Plushies.Length);
        }

        [Test]
        public void ClampClaw_StaysInsideCabinetBounds()
        {
            var (x, z) = FestivalBoothRules.ClampClaw(5f, -5f);
            Assert.AreEqual(FestivalBoothRules.CabinetHalfWidth, x, 0.001f);
            Assert.AreEqual(-FestivalBoothRules.CabinetHalfDepth, z, 0.001f);
        }

        [Test]
        public void FindNearestPlushie_ReturnsClosestWithinRadius()
        {
            var positions = new (float x, float z)[]
            {
                (-0.8f, -0.5f),
                (0.15f, 0.10f),
                (0.6f, 0.5f)
            };
            Assert.AreEqual(1, FestivalBoothRules.FindNearestPlushie(0f, 0f, positions));
            Assert.AreEqual(-1, FestivalBoothRules.FindNearestPlushie(5f, 5f, positions));
        }

        [Test]
        public void GrabSuccessChance_IsHighestAtCenterAndZeroOutside()
        {
            Assert.AreEqual(1f, FestivalBoothRules.GrabSuccessChance(0f), 0.001f);
            Assert.Greater(FestivalBoothRules.GrabSuccessChance(0.1f), FestivalBoothRules.GrabSuccessChance(0.35f));
            Assert.AreEqual(0f, FestivalBoothRules.GrabSuccessChance(1.0f), 0.001f);
        }
    }
}
