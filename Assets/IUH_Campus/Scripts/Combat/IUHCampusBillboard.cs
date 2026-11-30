using UnityEngine;

namespace IUHCampus.Combat
{
    /// <summary>Keeps a world-space HP bar facing the camera. Moved out of the Editor-only
    /// IUHFlyingMonsterSetup.cs, where it could not run in the game ("Missing Script").</summary>
    public sealed class IUHCampusBillboard : MonoBehaviour
    {
        private Camera m_Cam;

        private void LateUpdate()
        {
            if (m_Cam == null) m_Cam = Camera.main;
            if (m_Cam != null) transform.rotation = m_Cam.transform.rotation;
        }
    }
}
