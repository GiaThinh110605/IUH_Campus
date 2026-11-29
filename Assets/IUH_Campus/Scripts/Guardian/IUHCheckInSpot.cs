using System;
using IUHCampus.Guardian.Match3;
using UnityEngine;

namespace IUHCampus.Guardian
{
    public class IUHCheckInSpot : MonoBehaviour
    {
        [Header("Spot Details")]
        [SerializeField] private string m_SpotId = "SPOT_FOUNTAIN";
        [SerializeField] private string m_SpotName = "Đài Phun Nước Trung Tâm IUH";
        [SerializeField] private int m_RewardGold = 30;
        [SerializeField] private string m_SouvenirBadge = "Huy Hiệu Check-in: Đài Phun Nước IUH";
        [SerializeField] private float m_Radius = 2.8f;
        [SerializeField] private float m_DwellTimeRequired = 1.2f;

        [Header("Visuals")]
        [SerializeField] private GameObject m_HoloRing;
        [SerializeField] private GameObject m_BillboardPrompt;

        private Transform m_PlayerTransform;
        private float m_CurrentDwell = 0f;
        private bool m_HasCompleted = false;
        private bool m_Loaded;

        /// <summary>
        /// While the story prologue drives check-ins, spots don't trigger on their own; the story calls
        /// <see cref="CompleteNow"/> so the dialogue, photo flash and reward happen together.
        /// </summary>
        public static bool StoryControlled { get; set; }

        public string SpotId => m_SpotId;
        public bool HasCompleted { get { LoadState(); return m_HasCompleted; } }

        private void Start()
        {
            FindPlayer();
            LoadState();
            if (m_BillboardPrompt != null) m_BillboardPrompt.SetActive(false);
        }

        private void LoadState()
        {
            if (m_Loaded) return;
            m_Loaded = true;
            m_HasCompleted = PlayerPrefs.GetInt("IUH_CHECKIN_" + m_SpotId, 0) == 1;
        }

        /// <summary>Check in right away (photo flash + reward) unless already done. Returns true if it checked in.</summary>
        public bool CompleteNow()
        {
            LoadState();
            if (m_HasCompleted) return false;
            TriggerCheckIn();
            m_HasCompleted = true;
            return true;
        }

        private void FindPlayer()
        {
            var student = GameObject.Find("Campus Student") ?? GameObject.FindGameObjectWithTag("Player");
            if (student != null) m_PlayerTransform = student.transform;
            else if (Camera.main != null) m_PlayerTransform = Camera.main.transform;
        }

        private void Update()
        {
            if (m_PlayerTransform == null)
            {
                FindPlayer();
                if (m_PlayerTransform == null) return;
            }

            float dist = Vector3.Distance(new Vector3(transform.position.x, 0f, transform.position.z),
                                          new Vector3(m_PlayerTransform.position.x, 0f, m_PlayerTransform.position.z));
            bool isInside = dist <= m_Radius;

            if (m_BillboardPrompt != null && m_BillboardPrompt.activeSelf != isInside)
            {
                m_BillboardPrompt.SetActive(isInside);
            }

            var combat = Match3CombatManager.Instance;
            if (m_HasCompleted || StoryControlled || (combat != null && combat.BlocksExplorationInput))
            {
                m_CurrentDwell = 0f;
                return;
            }

            if (isInside)
            {
                m_CurrentDwell += Time.deltaTime;
                if (m_CurrentDwell >= m_DwellTimeRequired)
                {
                    TriggerCheckIn();
                }
            }
            else
            {
                m_CurrentDwell = 0f;
            }
        }

        private void TriggerCheckIn()
        {
            // Trigger shutter flash effect on HUD
            IUHCampus.DailyActivities.IUHCampusActivitiesHUD.Instance?.TriggerCameraFlash();

            // Connect to Daily Activities Manager & Album
            if (IUHCampus.DailyActivities.IUHCampusDailyActivitiesManager.Instance != null)
            {
                IUHCampus.DailyActivities.IUHCampusDailyActivitiesManager.Instance.TriggerCheckInSpot(m_SpotId, transform.position);
                m_HasCompleted = true;
                return;
            }

            // Audio & VFX
            IUHCombatAudio.PlayShield(); // Camera shutter click vibe
            IUHCombatAudio.PlayCoin();

            IUHCombatFloatingText.Spawn(transform.position + Vector3.up * 1.8f, $"📸 CHECK-IN: {m_SpotName}!", new Color(0.3f, 0.95f, 1f), 1.2f);

            if (!m_HasCompleted)
            {
                m_HasCompleted = true;
                PlayerPrefs.SetInt("IUH_CHECKIN_" + m_SpotId, 1);
                PlayerPrefs.Save();

                if (IUHGuardianInventory.Instance != null)
                {
                    IUHGuardianInventory.Instance.AddGold(m_RewardGold);
                    IUHGuardianInventory.Instance.AddItem(m_SouvenirBadge);
                }

                IUHCombatFloatingText.Spawn(transform.position + Vector3.up * 2.1f, $"✨ +{m_RewardGold} Vàng & {m_SouvenirBadge}", new Color(1f, 0.9f, 0.2f), 1.1f);
            }
        }
    }
}

