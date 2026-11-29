using System;

namespace IUHCampus.Guardian.SkyRaid
{
    public enum SkyRaidPhase { Idle, Warning, Raiders, BossIntro, Boss, Victory, Defeat }

    /// <summary>
    /// One sky raid: raiders hit landmark A, then the boss hits landmark B. Calls made in the wrong phase are ignored,
    /// so late hits or double kills from the game world can never end the raid twice.
    /// </summary>
    public sealed class SkyRaidSession
    {
        readonly int raiderCount;

        public SkyRaidPhase Phase { get; private set; } = SkyRaidPhase.Idle;
        public int RaidersLeft { get; private set; }
        public int RaidersKilled { get; private set; }
        public bool BossKilled { get; private set; }
        public int TargetHp { get; private set; } = SkyRaidRules.TargetHp;
        public bool IsOver => Phase == SkyRaidPhase.Victory || Phase == SkyRaidPhase.Defeat;
        public int BonusGold => Phase == SkyRaidPhase.Victory ? SkyRaidRules.DefendBonusGold : 0;

        public SkyRaidSession(int raiderCount = SkyRaidRules.RaiderCount)
        {
            if (raiderCount < 1) throw new ArgumentOutOfRangeException(nameof(raiderCount));
            this.raiderCount = raiderCount;
            RaidersLeft = raiderCount;
        }

        public void Begin() { if (Phase == SkyRaidPhase.Idle) Phase = SkyRaidPhase.Warning; }

        public void WarningDone() { if (Phase == SkyRaidPhase.Warning) Phase = SkyRaidPhase.Raiders; }

        public void RaiderKilled()
        {
            if (Phase != SkyRaidPhase.Raiders) return;
            RaidersKilled++;
            RaidersLeft = raiderCount - RaidersKilled;
            if (RaidersLeft == 0) Phase = SkyRaidPhase.BossIntro;
        }

        public void BossIntroDone()
        {
            if (Phase != SkyRaidPhase.BossIntro) return;
            TargetHp = SkyRaidRules.TargetHp;
            Phase = SkyRaidPhase.Boss;
        }

        public void KillBoss()
        {
            if (Phase != SkyRaidPhase.Boss) return;
            BossKilled = true;
            Phase = SkyRaidPhase.Victory;
        }

        public void DamageTarget(int damage)
        {
            if ((Phase != SkyRaidPhase.Raiders && Phase != SkyRaidPhase.Boss) || damage <= 0) return;
            TargetHp = Math.Max(0, TargetHp - damage);
            if (TargetHp == 0) Phase = SkyRaidPhase.Defeat;
        }
    }
}
