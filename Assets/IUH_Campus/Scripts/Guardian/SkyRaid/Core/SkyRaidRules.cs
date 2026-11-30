namespace IUHCampus.Guardian.SkyRaid
{
    // Numbers for the "Tập kích bầu trời" free-roam event (spec 2026-11-29-sky-raid-design.md §6).
    // Rebalanced after playtest: guard drones ("Drone bảo vệ IUH") only chip in; the player must fight.
    public static class SkyRaidRules
    {
        public const int RaiderCount = 6;
        public const int RaiderHp = 150;
        public const int RaiderGold = 15;
        public const float RaiderMinAltitude = 18f, RaiderMaxAltitude = 24f;
        public const int RaiderShotDamage = 1;
        public const float RaiderShotInterval = 1.4f;

        public const int BossHp = 1500;
        public const int BossGold = 80;
        public const float BossScale = 1.8f;
        public const float BossAltitude = 22f;
        public const int BossShotDamage = 3;
        public const int BossVolley = 3;
        public const float BossShotInterval = 2.5f;

        public const int AllyCount = 2;
        public const int AllyHp = 120;
        public const float AllyScale = 0.6f;
        public const float AllyRespawnSeconds = 15f;
        public const float AllyEngageRange = 45f;
        public const int AllyShotDamage = 3;
        public const float AllyShotInterval = 1.5f;

        public const int TargetHp = 100;
        public const int DefendBonusGold = 50;

        public const float FirstDelaySeconds = 90f;
        public const float IntervalSeconds = 180f;
        public const float MinAltitude = 15f;

        public const float PlayerBlasterInterval = 0.15f;
        public const int PlayerBlasterDamage = 10;
    }
}
