using System;

namespace IUHCampus.Guardian.PenaltyKick
{
    public enum PenaltyPhase
    {
        Idle,
        Aim,
        Power,
        Flight
    }

    public enum PenaltyOutcome
    {
        Goal,
        Saved,
        MissWide,
        MissOver
    }

    /// <summary>
    /// Pure rules for 1v1 Campus Penalty: 5 shots against a moving Drone/Mascot goalkeeper.
    /// Players lock horizontal Aim and Power/Curve; scoring 5/5 awards a clean-sweep bonus.
    /// </summary>
    public static class PenaltyRules
    {
        public const int ShotsPerRound = 5;
        public const int GoldPerGoal = 5;
        public const int CleanSweepBonus = 15;

        public const float GoalHalfWidth = 2.10f;
        public const float MaxAimHalfWidth = 2.45f;
        public const float KeeperPatrolHalfWidth = 1.65f;
        public const float KeeperSaveHalfWidth = 0.45f;
        public const float OverbarThreshold = 0.92f;
        public const float AimSweepSpeed = 1.15f;
        public const float PowerSweepSpeed = 1.40f;

        public static float Cursor(float seconds, float speed)
        {
            if (seconds < 0f) seconds = 0f;
            double phase = seconds * speed;
            float f = (float)(phase - Math.Floor(phase));
            return f < 0.5f ? f * 2f : 2f - f * 2f;
        }

        public static float AimTargetX(float cursorT)
        {
            float clamped = Clamp01(cursorT);
            return (clamped - 0.5f) * 2f * MaxAimHalfWidth;
        }

        public static float KeeperOffsetX(float seconds, int goalsScored)
        {
            float speed = 0.55f + goalsScored * 0.08f;
            return (float)Math.Sin(seconds * speed * Math.PI * 2.0) * KeeperPatrolHalfWidth;
        }

        public static PenaltyOutcome ResolveShot(float aimX, float powerT, float keeperX)
        {
            if (Math.Abs(aimX) > GoalHalfWidth) return PenaltyOutcome.MissWide;
            if (powerT > OverbarThreshold) return PenaltyOutcome.MissOver;
            if (Math.Abs(aimX - keeperX) <= KeeperSaveHalfWidth) return PenaltyOutcome.Saved;
            return PenaltyOutcome.Goal;
        }

        public static int Reward(int goals)
        {
            int clamped = Math.Max(0, Math.Min(ShotsPerRound, goals));
            return clamped * GoldPerGoal + (clamped >= ShotsPerRound ? CleanSweepBonus : 0);
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            return value > 1f ? 1f : value;
        }
    }
}
