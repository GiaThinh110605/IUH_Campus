using IUHCampus.Combat;
using UnityEngine;

namespace IUHCampus.Guardian.SkyRaid
{
    /// <summary>Crosshair aim for the player's drone blaster.</summary>
    public static class IUHSkyRaidAim
    {
        /// <summary>The live target closest to the aim direction, within <paramref name="maxAngle"/> degrees and <paramref name="maxRange"/> metres.</summary>
        public static IUHRealtimeMonsterTarget PickTarget(Vector3 origin, Vector3 forward, float maxAngle, float maxRange)
        {
            IUHRealtimeMonsterTarget best = null;
            float bestScore = float.MaxValue;
            foreach (var t in Object.FindObjectsByType<IUHRealtimeMonsterTarget>(FindObjectsSortMode.None))
            {
                if (t.IsDead || !t.isActiveAndEnabled) continue;
                Vector3 to = t.transform.position - origin;
                float dist = to.magnitude;
                if (dist > maxRange || dist < 0.01f) continue;
                float angle = Vector3.Angle(forward, to);
                if (angle > maxAngle) continue;
                float score = angle * 2f + dist * 0.05f;
                if (score < bestScore) { bestScore = score; best = t; }
            }
            return best;
        }
    }
}
