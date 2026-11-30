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
            for (int i = 0; i < SkyRaidRules.RaiderCount; i++) s.RaiderKilled();
            Assert.AreEqual(SkyRaidPhase.BossIntro, s.Phase);
            s.BossIntroDone();
            Assert.AreEqual(SkyRaidPhase.Boss, s.Phase);
            s.KillBoss();
            Assert.AreEqual(SkyRaidPhase.Victory, s.Phase);
            Assert.IsTrue(s.IsOver);
            Assert.IsTrue(s.BossKilled);
            Assert.AreEqual(SkyRaidRules.RaiderCount, s.RaidersKilled);
            Assert.AreEqual(50, s.BonusGold);
        }

        [Test] public void BossOnlyAfterAllRaiders()
        {
            var s = Fighting();
            for (int i = 0; i < SkyRaidRules.RaiderCount - 1; i++) s.RaiderKilled();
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
            for (int i = 0; i < SkyRaidRules.RaiderCount; i++) s.RaiderKilled();
            s.BossIntroDone();
            Assert.AreEqual(100, s.TargetHp);
        }

        [Test] public void CallsAfterOver_AreIgnored()
        {
            var s = Fighting();
            for (int i = 0; i < SkyRaidRules.RaiderCount; i++) s.RaiderKilled();
            s.BossIntroDone();
            s.KillBoss();
            s.DamageTarget(999);
            s.RaiderKilled();
            s.KillBoss();
            Assert.AreEqual(SkyRaidPhase.Victory, s.Phase);
            Assert.AreEqual(100, s.TargetHp);
            Assert.AreEqual(SkyRaidRules.RaiderCount, s.RaidersKilled);
        }

        [Test] public void DamageOutsideFight_Ignored()
        {
            var s = new SkyRaidSession();
            s.Begin();
            s.DamageTarget(50);
            Assert.AreEqual(100, s.TargetHp);
            s.WarningDone();
            for (int i = 0; i < SkyRaidRules.RaiderCount; i++) s.RaiderKilled();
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
            Assert.AreEqual(1.8f, SkyRaidRules.BossScale);
            Assert.AreEqual(2, SkyRaidRules.AllyCount);
            Assert.AreEqual(0.6f, SkyRaidRules.AllyScale);
            Assert.AreEqual(100, SkyRaidRules.TargetHp);
            Assert.AreEqual(90f, SkyRaidRules.FirstDelaySeconds);
            Assert.AreEqual(180f, SkyRaidRules.IntervalSeconds);
            Assert.AreEqual(15f, SkyRaidRules.MinAltitude);
        }

        // Balance (playtest 2026-11-29: the IUH guard drones won the whole raid alone in ~40 s).
        // Worst case: every enemy shot hits the landmark, nobody else helps.
        static float SecondsToDestroyTarget(int shooters, float damagePerShot, float interval) =>
            SkyRaidRules.TargetHp / (shooters * damagePerShot / interval);

        static float AllyDps => SkyRaidRules.AllyCount * SkyRaidRules.AllyShotDamage / SkyRaidRules.AllyShotInterval;
        static float PlayerBlasterDps => SkyRaidRules.PlayerBlasterDamage / SkyRaidRules.PlayerBlasterInterval;

        static float RaiderSeconds => SecondsToDestroyTarget(SkyRaidRules.RaiderCount, SkyRaidRules.RaiderShotDamage, SkyRaidRules.RaiderShotInterval);
        static float BossSeconds => SecondsToDestroyTarget(1, SkyRaidRules.BossShotDamage * SkyRaidRules.BossVolley, SkyRaidRules.BossShotInterval);

        [Test] public void Balance_GuardDronesAloneCannotWin()
        {
            // Raiders spend every 2nd shot on guard drones, so the landmark lasts up to twice as long.
            Assert.Less(AllyDps * RaiderSeconds * 2f, 0.5f * SkyRaidRules.RaiderCount * SkyRaidRules.RaiderHp, "guard drones clear the raiders alone");
            Assert.Less(AllyDps * BossSeconds, 0.5f * SkyRaidRules.BossHp, "guard drones kill the boss alone");
        }

        [Test] public void Balance_IsHarderThanFirstPlaytest()
        {
            Assert.GreaterOrEqual(SkyRaidRules.RaiderCount * SkyRaidRules.RaiderHp, 2 * 4 * 60, "raider wave total HP");
            Assert.GreaterOrEqual(SkyRaidRules.BossHp, 2 * 600, "boss HP");
        }

        [Test] public void Balance_PlayerCanStillWin()
        {
            // Player's drone blaster plus guard drones, before the landmark falls, with 20% margin.
            Assert.GreaterOrEqual((PlayerBlasterDps + AllyDps) * RaiderSeconds, 1.2f * SkyRaidRules.RaiderCount * SkyRaidRules.RaiderHp, "raider wave");
            Assert.GreaterOrEqual((PlayerBlasterDps + AllyDps) * BossSeconds, 1.2f * SkyRaidRules.BossHp, "boss");
        }
    }
}
