using System;

namespace IUHCampus.Guardian.FestivalBooth
{
    public enum BoothPhase
    {
        Idle,
        Aiming,
        Lowering,
        Lifting,
        Returning,
        RoundEnd
    }

    public readonly struct PlushieDef
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly int GoldReward;

        public PlushieDef(string id, string displayName, int goldReward)
        {
            Id = id;
            DisplayName = displayName;
            GoldReward = goldReward;
        }
    }

    /// <summary>
    /// Pure rules for the Festival Claw Machine minigame: move the claw in X/Z inside the cabinet,
    /// drop to grab one of 15 plushies, lift, and deliver to the prize chute.
    /// </summary>
    public static class FestivalBoothRules
    {
        public const int PlaysPerRound = 5;
        public const float GrabRadius = 0.48f;
        public const float CabinetHalfWidth = 0.95f;
        public const float CabinetHalfDepth = 0.75f;
        public const float ClawMoveSpeed = 1.65f;

        public static readonly PlushieDef[] Plushies =
        {
            new PlushieDef("Bear", "Gấu Bông", 10),
            new PlushieDef("Cat", "Mèo Bông", 10),
            new PlushieDef("Chick", "Gà Con", 8),
            new PlushieDef("Crocodile", "Cá Sấu", 14),
            new PlushieDef("Dog", "Cún Bông", 10),
            new PlushieDef("Elephant", "Voi Con", 14),
            new PlushieDef("Fox", "Cáo Nhỏ", 12),
            new PlushieDef("Koala", "Gấu Koala", 14),
            new PlushieDef("Lion", "Sư Tử", 18),
            new PlushieDef("Panda", "Gấu Trúc", 16),
            new PlushieDef("Penguin", "Chim Cánh Cụt", 12),
            new PlushieDef("Pig", "Heo Hồng", 8),
            new PlushieDef("Rabbit", "Thỏ Trắng", 10),
            new PlushieDef("Shark", "Cá Mập", 25),
            new PlushieDef("Unicorn", "Kỳ Lân (Hiếm)", 35)
        };

        public static (float x, float z) ClampClaw(float x, float z, float halfW = CabinetHalfWidth, float halfD = CabinetHalfDepth)
        {
            float cx = x < -halfW ? -halfW : (x > halfW ? halfW : x);
            float cz = z < -halfD ? -halfD : (z > halfD ? halfD : z);
            return (cx, cz);
        }

        public static int FindNearestPlushie(float clawX, float clawZ, (float x, float z)[] positions, float radius = GrabRadius)
        {
            if (positions == null || positions.Length == 0) return -1;
            int bestIdx = -1;
            float bestDistSq = radius * radius;
            for (int i = 0; i < positions.Length; i++)
            {
                float dx = positions[i].x - clawX;
                float dz = positions[i].z - clawZ;
                float d2 = dx * dx + dz * dz;
                if (d2 <= bestDistSq)
                {
                    bestDistSq = d2;
                    bestIdx = i;
                }
            }
            return bestIdx;
        }

        public static float GrabSuccessChance(float distance, float radius = GrabRadius)
        {
            if (radius <= 0f || distance > radius) return 0f;
            float norm = 1f - (distance / radius);
            // Dead-center alignment guarantees high grab rate; edge alignment is lower
            return 0.45f + 0.55f * norm;
        }
    }
}
