using Unity.Cinemachine;
using UnityEngine;

namespace IUHCampus.Core
{
    /// <summary>
    /// Keeps the third-person camera above the ground when the player looks up at the sky.
    /// The campus turns Cinemachine obstacle avoidance off (it made the camera jitter), so without this
    /// a steep upward look swings the camera under the floor. When that would happen the camera slides
    /// along its arm towards the player, the way most third-person games do; its rotation is unchanged.
    /// </summary>
    [AddComponentMenu("IUH Campus/Camera Ground Guard")]
    public sealed class IUHCameraGroundGuard : CinemachineExtension
    {
        [Tooltip("Minimum height of the camera above the ground (m).")]
        public float Clearance = 0.35f;
        [Tooltip("How far below the player's eyes to look for the ground (m).")]
        public float ProbeDepth = 30f;
        [Tooltip("Surfaces higher than this above the player's feet are not treated as ground (m).")]
        public float MaxStepHeight = 1f;

        private readonly RaycastHit[] m_Hits = new RaycastHit[16];

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage,
            ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Body) return;
            Transform follow = vcam.Follow;
            if (follow == null) return;

            Vector3 pivot = follow.position;
            Vector3 camPos = state.GetCorrectedPosition();
            if (camPos.y >= pivot.y) return; // only a camera swung below the player's eyes can sink into the floor
            // Ground is near the player's feet: ignore tree canopies, awnings and roofs above that.
            float maxGround = follow.root.position.y + MaxStepHeight;
            if (!TryGroundHeight(new Vector3(camPos.x, pivot.y + 0.5f, camPos.z), follow.root, maxGround, out float ground)) return;

            float minY = ground + Clearance;
            if (camPos.y >= minY) return;

            Vector3 fixedPos;
            if (pivot.y > minY && camPos.y < pivot.y)
            {
                // Slide along the arm from the pivot to the camera until it clears the ground.
                float t = (pivot.y - minY) / (pivot.y - camPos.y);
                fixedPos = pivot + (camPos - pivot) * Mathf.Clamp01(t);
            }
            else
            {
                fixedPos = new Vector3(camPos.x, minY, camPos.z);
            }
            state.PositionCorrection += fixedPos - camPos;
        }

        private bool TryGroundHeight(Vector3 origin, Transform ignoreRoot, float maxHeight, out float height)
        {
            height = float.NegativeInfinity;
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, m_Hits, ProbeDepth, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var col = m_Hits[i].collider;
                if (ignoreRoot != null && col.transform.IsChildOf(ignoreRoot)) continue;
                float y = m_Hits[i].point.y;
                if (y <= maxHeight && y > height) height = y;
            }
            return !float.IsNegativeInfinity(height);
        }
    }
}
