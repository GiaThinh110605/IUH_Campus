using System;

namespace IUHCampus.Guardian.FestivalBooth
{
    public enum BoothPhase
    {
        Idle,
        Aim,
        Power,
        Flight,
        RoundEnd
    }

    public readonly struct BoothRoundSummary
    {
        public readonly int KnockedCans;
        public readonly int ThrowsUsed;
        public readonly bool IsCleared;
        public readonly bool IsJackpot;
        public readonly int GoldReward;

        public BoothRoundSummary(int knockedCans, int throwsUsed, bool isCleared, bool isJackpot, int goldReward)
        {
            KnockedCans = knockedCans;
            ThrowsUsed = throwsUsed;
            IsCleared = isCleared;
            IsJackpot = isJackpot;
            GoldReward = goldReward;
        }
    }

    /// <summary>
    /// Pure rules for the Festival Can-Knockdown booth: 5 throws to topple a 6-can pyramid
    /// on a moving platform, with a Jackpot bonus for clearing all cans on the first throw.
    /// </summary>
    public static class FestivalBoothRules
    {
        public const int ThrowsPerRound = 5;
        public const int TotalCans = 6;
        public const int GoldPerCan = 4;
        public const int ClearBonus = 12;
        public const int JackpotBonus = 25;

        public const float MinThrowSpeed = 10.5f;
        public const float MaxThrowSpeed = 19.5f;
        public const float MaxAimAngleDeg = 22f;
        public const float AimSweepSpeed = 1.05f;
        public const float PowerSweepSpeed = 1.35f;

        /// <summary>Triangle wave 0 -> 1 -> 0 for aim/power meters.</summary>
        public static float Cursor(float seconds, float speed)
        {
            if (seconds < 0f) seconds = 0f;
            double phase = seconds * speed;
            float f = (float)(phase - Math.Floor(phase));
            return f < 0.5f ? f * 2f : 2f - f * 2f;
        }

        /// <summary>Maps normalized cursor [0..1] to horizontal aim angle in degrees.</summary>
        public static float AimAngleDegrees(float cursorT)
        {
            float clamped = Clamp01(cursorT);
            return (clamped - 0.5f) * 2f * MaxAimAngleDeg;
        }

        /// <summary>Maps normalized cursor [0..1] to projectile launch speed.</summary>
        public static float ThrowSpeed(float powerT)
        {
            float clamped = Clamp01(powerT);
            return MinThrowSpeed + (MaxThrowSpeed - MinThrowSpeed) * clamped;
        }

        /// <summary>Horizontal oscillation offset of the moving can platform.</summary>
        public static float TargetOffsetX(float seconds, float amplitude, float frequency)
        {
            return (float)Math.Sin(seconds * frequency * Math.PI * 2.0) * amplitude;
        }

        public static BoothRoundSummary EvaluateRound(int knockedCans, int throwsUsed)
        {
            int cans = Math.Max(0, Math.Min(TotalCans, knockedCans));
            int throwsCount = Math.Max(1, Math.Min(ThrowsPerRound, throwsUsed));
            bool cleared = cans >= TotalCans;
            bool jackpot = cleared && throwsCount == 1;

            int gold = cans * GoldPerCan;
            if (cleared) gold += ClearBonus;
            if (jackpot) gold += JackpotBonus;

            return new BoothRoundSummary(cans, throwsCount, cleared, jackpot, gold);
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            return value > 1f ? 1f : value;
        }
    }
}
