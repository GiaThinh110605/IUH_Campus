using Unity.Cinemachine;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace IUHCampus.Core
{
    /// <summary>
    /// Third-person camera framing (playtest 30/11): the whole body in view, a bit farther back,
    /// and mouse-wheel zoom. The chosen distance is kept between sessions.
    /// </summary>
    public static class IUHCameraZoom
    {
        public const float MinDistance = 2.5f;
        public const float MaxDistance = 10f;
        public const float DefaultDistance = 6f;
        public const float StepPerNotch = 0.75f;
        public static readonly Vector3 NormalShoulderOffset = new Vector3(0.5f, 0.2f, 0f);

        private const string PrefKey = "IUH_CameraDistance";
        private static float? s_Distance;

        /// <summary>Framing a screen needs for a while (the wardrobe), without changing the saved wheel distance.</summary>
        public static float? TemporaryDistance { get; set; }

        /// <summary>Distance the player picked with the wheel (aiming still pulls in closer).</summary>
        public static float Distance
        {
            get
            {
                if (TemporaryDistance.HasValue) return TemporaryDistance.Value;
                if (s_Distance == null) s_Distance = Mathf.Clamp(PlayerPrefs.GetFloat(PrefKey, DefaultDistance), MinDistance, MaxDistance);
                return s_Distance.Value;
            }
            set
            {
                s_Distance = Mathf.Clamp(value, MinDistance, MaxDistance);
                PlayerPrefs.SetFloat(PrefKey, s_Distance.Value);
            }
        }

        /// <summary>Wheel up (positive notches) moves closer, wheel down moves away.</summary>
        public static float Step(float distance, float notches) =>
            Mathf.Clamp(distance - notches * StepPerNotch, MinDistance, MaxDistance);

        /// <summary>Mouse-wheel notches this frame (0 when nothing moved).</summary>
        public static float ReadScrollNotches()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                float y = Mouse.current.scroll.ReadValue().y;
                // Windows reports 120 per wheel notch; some mice/touchpads report small values.
                if (Mathf.Abs(y) > 0.01f) return Mathf.Clamp(Mathf.Abs(y) >= 60f ? y / 120f : y, -3f, 3f);
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.mouseScrollDelta.y;
#else
            return 0f;
#endif
        }

        /// <summary>Applies the wheel to <see cref="Distance"/>. Returns true when it changed.</summary>
        public static bool HandleWheel()
        {
            float notches = ReadScrollNotches();
            if (Mathf.Abs(notches) < 0.01f) return false;
            Distance = Step(Distance, notches);
            return true;
        }

        /// <summary>
        /// Default framing plus wall avoidance: with a longer arm the camera would otherwise end up
        /// inside buildings. The player itself (tag Player) and triggers are ignored.
        /// </summary>
        public static void ConfigureFollow(CinemachineThirdPersonFollow follow)
        {
            if (follow == null) return;
            follow.CameraDistance = Distance;
            follow.ShoulderOffset = NormalShoulderOffset;
            follow.Damping = new Vector3(0.02f, 0.02f, 0.02f);
            var avoid = follow.AvoidObstacles;
            avoid.Enabled = true;
            avoid.CollisionFilter = LayerMask.GetMask("Default");
            avoid.IgnoreTag = "Player";
            avoid.CameraRadius = 0.2f;
            avoid.DampingIntoCollision = 0f;
            avoid.DampingFromCollision = 0.4f;
            follow.AvoidObstacles = avoid;
        }
    }
}
