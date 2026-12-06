using StarterAssets;
using UnityEngine;

namespace IUHCampus.Guardian.Visual
{
    /// <summary>
    /// Lands the player's root on the floor. The (customised) ThirdPersonController counts the root as grounded while it
    /// is still up to 0.45 m above the floor and then stops gravity, and while idle it stops moving at all: the root hung
    /// in the air (playtest 30/11) and every jump ended with a slow 0.45 m drift. Runs after the controller, never while
    /// the root is rising (jump take-off, stairs) and never during flight; higher falls stay with the controller.
    /// </summary>
    [DefaultExecutionOrder(50)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class IUHPlayerGroundSnap : MonoBehaviour
    {
        private const float MaxSnap = .6f;          // above this the controller is really airborne and falls by itself
        private const float Tolerance = .03f;       // skin width and contact noise: no Move while standing (no jitter)
        private const float CastLift = .05f;
        private const float StartSpeed = 2.5f;
        private const float FallGravity = 22f;

        private CharacterController capsule;
        private ThirdPersonController controller;
        private readonly RaycastHit[] hits = new RaycastHit[8];
        private float lastY, speed;
        private bool hasLast;

        private void Awake()
        {
            capsule = GetComponent<CharacterController>();
            controller = GetComponent<ThirdPersonController>();
        }

        private void OnEnable() { hasLast = false; speed = 0f; }

        private void Update()
        {
            float y = transform.position.y;
            bool rising = hasLast && y > lastY + .0005f;
            hasLast = true;
            if (!capsule.enabled || rising || (controller != null && controller.LockMovementAndGravity)
                || !TryGap(out float gap) || gap <= Tolerance)
            {
                speed = 0f;
                lastY = transform.position.y;
                return;
            }
            speed = Mathf.Max(speed, StartSpeed) + FallGravity * Time.deltaTime;
            capsule.Move(Vector3.down * Mathf.Min(gap - Tolerance * .5f, speed * Time.deltaTime));
            lastY = transform.position.y;
        }

        /// <summary>Distance from the bottom of the capsule down to the nearest floor under it (within MaxSnap).</summary>
        private bool TryGap(out float gap)
        {
            gap = float.PositiveInfinity;
            float scale = Mathf.Abs(transform.lossyScale.y);
            float radius = capsule.radius * scale;
            float probeRadius = radius * .9f;
            Vector3 bottomCenter = transform.TransformPoint(capsule.center) + Vector3.down * (capsule.height * scale * .5f - radius);
            Vector3 origin = bottomCenter + Vector3.up * CastLift;
            float extra = CastLift + (radius - probeRadius);
            int count = Physics.SphereCastNonAlloc(origin, probeRadius, Vector3.down, hits, MaxSnap + extra,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.collider == capsule || hit.transform.IsChildOf(transform)) continue;
                // Ignore vertical walls / steep ledges so jumping next to a wall or flowerbed never stalls mid-air.
                if (hit.distance > 0f && hit.normal.y < .5f) continue;
                // Already touching something (resting on an edge): stay put rather than pushing into it every frame.
                gap = Mathf.Min(gap, hit.distance <= 0f ? 0f : hit.distance - extra);
            }
            return !float.IsPositiveInfinity(gap);
        }
    }
}
