using System;
using IUHCampus.Guardian.Story;
using NUnit.Framework;

namespace IUHCampus.Guardian.SkyRaid.Tests
{
    public class SkyRaidSessionTests
    {
        static SkyRaidSession Fighting()
        {
            var s = new SkyRaidSession();
            s.Begin();
            s.WarningDone();
            return s;
        }

        [Test] public void FullRaid_RaidersThenBossThenVictory()
        {
            var s = Fighting();
            Assert.AreEqual(SkyRaidPhase.Raiders, s.Phase);
            for (int i = 0; i < 4; i++) s.RaiderKilled();
            Assert.AreEqual(SkyRaidPhase.BossIntro, s.Phase);
            s.BossIntroDone();
            Assert.AreEqual(SkyRaidPhase.Boss, s.Phase);
            s.KillBoss();
            Assert.AreEqual(SkyRaidPhase.Victory, s.Phase);
            Assert.IsTrue(s.IsOver);
            Assert.IsTrue(s.BossKilled);
            Assert.AreEqual(4, s.RaidersKilled);
            Assert.AreEqual(50, s.BonusGold);
        }

        [Test] public void BossOnlyAfterAllRaiders()
        {
            var s = Fighting();
            for (int i = 0; i < 3; i++) s.RaiderKilled();
            Assert.AreEqual(SkyRaidPhase.Raiders, s.Phase);
            Assert.AreEqual(1, s.RaidersLeft);
            s.KillBoss();
            Assert.AreEqual(SkyRaidPhase.Raiders, s.Phase);
            Assert.IsFalse(s.BossKilled);
        }

        [Test] public void TargetDestroyed_Defeat_NoBonus()
        {
            var s = Fighting();
            s.DamageTarget(60);
            Assert.AreEqual(40, s.TargetHp);
            s.DamageTarget(60);
            Assert.AreEqual(SkyRaidPhase.Defeat, s.Phase);
            Assert.AreEqual(0, s.TargetHp);
            Assert.AreEqual(0, s.BonusGold);
        }

        [Test] public void BossPhaseResetsTargetHp()
        {
            var s = Fighting();
            s.DamageTarget(30);
            for (int i = 0; i < 4; i++) s.RaiderKilled();
            s.BossIntroDone();
            Assert.AreEqual(100, s.TargetHp);
        }

        [Test] public void CallsAfterOver_AreIgnored()
        {
            var s = Fighting();
            for (int i = 0; i < 4; i++) s.RaiderKilled();
            s.BossIntroDone();
            s.KillBoss();
            s.DamageTarget(999);
            s.RaiderKilled();
            s.KillBoss();
            Assert.AreEqual(SkyRaidPhase.Victory, s.Phase);
            Assert.AreEqual(100, s.TargetHp);
            Assert.AreEqual(4, s.RaidersKilled);
        }

        [Test] public void DamageOutsideFight_Ignored()
        {
            var s = new SkyRaidSession();
            s.Begin();
            s.DamageTarget(50);
            Assert.AreEqual(100, s.TargetHp);
            s.WarningDone();
            for (int i = 0; i < 4; i++) s.RaiderKilled();
            s.DamageTarget(50);
            Assert.AreEqual(SkyRaidPhase.BossIntro, s.Phase);
            Assert.AreEqual(100, s.TargetHp);
        }

        [Test] public void Begin_OnlyFromIdle()
        {
            var s = Fighting();
            s.Begin();
            Assert.AreEqual(SkyRaidPhase.Raiders, s.Phase);
        }

        [Test] public void PickZone_NeverRepeatsLast()
        {
            var rng = new Random(7);
            int last = -1;
            for (int i = 0; i < 200; i++)
            {
                int next = AftershockSchedule.PickZone(() => rng.NextDouble(), 5, last);
                Assert.AreNotEqual(last, next);
                Assert.That(next, Is.InRange(0, 4));
                last = next;
            }
        }

        [Test] public void Rules_MatchSpec()
        {
            Assert.AreEqual(4, SkyRaidRules.RaiderCount);
            Assert.AreEqual(60, SkyRaidRules.RaiderHp);
            Assert.AreEqual(600, SkyRaidRules.BossHp);
            Assert.AreEqual(1.8f, SkyRaidRules.BossScale);
            Assert.AreEqual(2, SkyRaidRules.AllyCount);
            Assert.AreEqual(0.6f, SkyRaidRules.AllyScale);
            Assert.AreEqual(100, SkyRaidRules.TargetHp);
            Assert.AreEqual(90f, SkyRaidRules.FirstDelaySeconds);
            Assert.AreEqual(180f, SkyRaidRules.IntervalSeconds);
            Assert.AreEqual(15f, SkyRaidRules.MinAltitude);
        }
    }
}
