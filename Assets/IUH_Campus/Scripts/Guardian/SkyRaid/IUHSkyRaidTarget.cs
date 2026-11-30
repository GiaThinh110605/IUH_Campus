using System;
using UnityEngine;

namespace IUHCampus.Guardian.SkyRaid
{
    /// <summary>A campus landmark the sky raid attacks. Raid drones circle <see cref="Center"/> and call <see cref="Hit"/>.</summary>
    public sealed class IUHSkyRaidTarget : MonoBehaviour
    {
        [SerializeField] private string m_TargetId = "stage";
        [SerializeField] private string m_DisplayName = "Sân khấu";
        [SerializeField] private float m_OrbitRadius = 14f;
        [Tooltip("Drones circling this landmark stay at least this high (clear of tall buildings nearby).")]
        [SerializeField] private float m_MinAltitude;

        public string TargetId => m_TargetId;
        public string DisplayName => m_DisplayName;
        public float OrbitRadius => m_OrbitRadius;
        public float MinAltitude => m_MinAltitude;

        public void SetMinAltitude(float metres) => m_MinAltitude = Mathf.Max(0f, metres);
        public Vector3 Center => transform.position;

        public event Action<int> Damaged;

        public void Configure(string targetId, string displayName, float orbitRadius)
        {
            m_TargetId = targetId;
            m_DisplayName = displayName;
            m_OrbitRadius = orbitRadius;
        }

        public void Hit(int damage)
        {
            if (damage <= 0) return;
            Damaged?.Invoke(damage);
        }
    }
}
