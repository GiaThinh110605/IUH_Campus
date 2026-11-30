using System;

namespace IUHCampus.Guardian.Basketball
{
    public enum ShotZone { Green, Orange, Red }

    public enum ShotOutcome { Score, RimOut, MissLeft, MissRight, MissShort, MissLong }

    /// <summary>
    /// Basketball minigame rules: each shot locks a DIRECTION bar then a POWER bar. Both bars share the same zones,
    /// symmetric around the middle: green, orange on each side, red at the ends. Every basket made this round
    /// narrows the green zone and speeds up the cursor.
    /// </summary>
    public static class BasketballRules
    {
        public const int BallsPerRound = 5;
        public const int GoldPerBasket = 5;
        public const int PerfectBonus = 10;
        public const float OrangeWidth = .15f;

        private const float StartGreen = .20f, GreenStep = .025f, MinGreen = .08f;
        private const float StartSpeed = .9f, SpeedStep = .15f;

        public static float GreenWidth(int made) => Math.Max(MinGreen, StartGreen - GreenStep * made);

        /// <summary>Full sweeps (0 → 1 → 0) per second.</summary>
        public static float CursorSpeed(int made) => StartSpeed + SpeedStep * made;

        /// <summary>Triangle wave 0 → 1 → 0, one sweep every 1 / speed seconds.</summary>
        public static float Cursor(float seconds, float speed)
        {
            double phase = seconds * speed;
            float f = (float)(phase - Math.Floor(phase));
            return f < .5f ? f * 2f : 2f - f * 2f;
        }

        public static ShotZone ZoneAt(float t, int made)
        {
            float off = Math.Abs(t - .5f);
            float halfGreen = GreenWidth(made) * .5f;
            if (off <= halfGreen) return ShotZone.Green;
            return off <= halfGreen + OrangeWidth ? ShotZone.Orange : ShotZone.Red;
        }

        public static ShotOutcome Resolve(float directionT, float powerT, int made)
        {
            ShotZone direction = ZoneAt(directionT, made), power = ZoneAt(powerT, made);
            if (direction == ShotZone.Red) return directionT < .5f ? ShotOutcome.MissLeft : ShotOutcome.MissRight;
            if (power == ShotZone.Red) return powerT < .5f ? ShotOutcome.MissShort : ShotOutcome.MissLong;
            return direction == ShotZone.Green && power == ShotZone.Green ? ShotOutcome.Score : ShotOutcome.RimOut;
        }

        public static int Reward(int made) =>
            made * GoldPerBasket + (made >= BallsPerRound ? PerfectBonus : 0);
    }
}
