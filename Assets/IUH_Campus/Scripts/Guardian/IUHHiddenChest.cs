using System;
using UnityEngine;
using StarterAssets;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace IUHCampus.Guardian
{
    public class IUHHiddenChest : MonoBehaviour
    {
        [Header("Chest Configuration")]
        [SerializeField] private string m_ChestId = "CHEST_CANTEEN";
        [SerializeField] private string m_ChestName = "Rương Kho Báu Căn Tin";
        [SerializeField] private int m_RewardGold = 50;
        [SerializeField] private string m_RewardItem = "Bình Dược Liệu Nano (+50 HP)";
        [SerializeField] private float m_InteractRadius = 3.0f;
        [SerializeField] private KeyCode m_InteractKey = KeyCode.E;

        [Header("Random Reward Pool (nếu bỏ trống sẽ dùng m_RewardItem)")]
        [SerializeField] private string[] m_RewardItemPool = new string[]
        {
            "Bình Dược Liệu Nano (+50 HP)",
            "Khiên Năng Lượng (+30 Shield)",
            "Đạn Plasma x10",
            "Tên Lửa Micro x3",
            "Túi Vàng Nhỏ (+25 Vàng)",
        };
        [SerializeField] private int m_RewardGoldMin = 30;
        [SerializeField] private int m_RewardGoldMax = 100;

        [Header("Components")]
        [SerializeField] private Transform m_LidTransform;
        [SerializeField] private GameObject m_PromptObject;
        [SerializeField] private Light m_AuraLight;

        private bool m_IsOpened = false;
        private Transform m_PlayerTransform;
        private bool m_IsOpening = false;
        private float m_OpenProgress = 0f;

        private void Start()
        {
            FindPlayer();
            if (GetComponentInChildren<Collider>() == null)
            {
                var box = gameObject.AddComponent<BoxCollider>();
                box.size = new Vector3(1.4f, 1.2f, 1.4f);
                box.center = new Vector3(0f, 0.6f, 0f);
            }
            m_IsOpened = PlayerPrefs.GetInt("IUH_CHEST_" + m_ChestId, 0) == 1;

            if (m_IsOpened)
            {
                if (m_LidTransform != null) m_LidTransform.localRotation = Quaternion.Euler(-65f, 0f, 0f);
                if (m_AuraLight != null) m_AuraLight.enabled = false;
                if (m_PromptObject != null) m_PromptObject.SetActive(false);
            }
            else
            {
                if (m_PromptObject != null) m_PromptObject.SetActive(false);
            }
        }

        private void FindPlayer()
        {
            var student = GameObject.Find("Campus Student") ?? GameObject.FindGameObjectWithTag("Player");
            if (student != null) m_PlayerTransform = student.transform;
            else if (Camera.main != null) m_PlayerTransform = Camera.main.transform;
        }

        private void Update()
        {
            if (m_IsOpening)
            {
                m_OpenProgress += Time.deltaTime * 3.5f;
                if (m_LidTransform != null)
                {
                    m_LidTransform.localRotation = Quaternion.Euler(Mathf.Lerp(0f, -65f, m_OpenProgress), 0f, 0f);
                }
                if (m_OpenProgress >= 1f) m_IsOpening = false;
                return;
            }

            if (m_IsOpened) return;

            if (m_PlayerTransform == null)
            {
                FindPlayer();
                if (m_PlayerTransform == null) return;
            }

            float dist = Vector3.Distance(transform.position, m_PlayerTransform.position);
            bool inRange = dist <= m_InteractRadius;
            bool isMobile = Application.isMobilePlatform ||
                (IUHCampus.UI.IUHMobileControlsUI.Instance != null &&
                 IUHCampus.UI.IUHMobileControlsUI.Instance.gameObject.activeInHierarchy);

            // Prompt chỉ hiển thị trên PC khi trong range
            if (m_PromptObject != null)
            {
                bool showPrompt = inRange && !isMobile;
                if (m_PromptObject.activeSelf != showPrompt)
                    m_PromptObject.SetActive(showPrompt);
            }

            if (inRange)
            {
                if (isMobile)
                {
                    // Mobile: chạm vào vùng → tự động mở, không cần nhấn gì
                    OpenChest();
                    return;
                }
                else
                {
                    // PC: nhấn E để mở
                    if (Input.GetKeyDown(m_InteractKey) || IUHCampus.Core.IUHInputHelper.IsInteractKeyDown())
                    {
                        OpenChest();
                        return;
                    }
                }
            }
        }

        private static bool TryGetTapPosition(out Vector2 tapPos)
        {
#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                tapPos = Touchscreen.current.primaryTouch.position.ReadValue();
                return true;
            }
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                tapPos = Mouse.current.position.ReadValue();
                return true;
            }
#endif
            if (Input.touchCount > 0 && Input.GetTouch(0).phase == UnityEngine.TouchPhase.Began)
            {
                tapPos = Input.GetTouch(0).position;
                return true;
            }
            if (Input.GetMouseButtonDown(0))
            {
                tapPos = Input.mousePosition;
                return true;
            }
            tapPos = Vector2.zero;
            return false;
        }

        public void OpenChest()
        {
            if (m_IsOpened) return;
            m_IsOpened = true;
            m_IsOpening = true;
            m_OpenProgress = 0f;

            PlayerPrefs.SetInt("IUH_CHEST_" + m_ChestId, 1);
            PlayerPrefs.Save();

            if (m_PromptObject != null) m_PromptObject.SetActive(false);
            if (m_AuraLight != null) m_AuraLight.color = new Color(0.2f, 1f, 0.4f);

            // Phần thưởng ngẫu nhiên
            int goldReward = (m_RewardGoldMin > 0 || m_RewardGoldMax > 0)
                ? UnityEngine.Random.Range(m_RewardGoldMin, m_RewardGoldMax + 1)
                : m_RewardGold;

            string itemReward = m_RewardItem;
            if (m_RewardItemPool != null && m_RewardItemPool.Length > 0)
                itemReward = m_RewardItemPool[UnityEngine.Random.Range(0, m_RewardItemPool.Length)];

            // Reward Gold & Item
            if (IUHGuardianInventory.Instance != null)
            {
                IUHGuardianInventory.Instance.AddGold(goldReward);
                if (!string.IsNullOrEmpty(itemReward))
                {
                    IUHGuardianInventory.Instance.AddItem(itemReward);
                }
            }

            // Audio & VFX
            IUHCombatAudio.PlayCoin();
            IUHCombatFloatingText.Spawn(transform.position + Vector3.up * 1.5f, $"🎁 +{goldReward} VÀNG!", new Color(1f, 0.9f, 0.2f), 1.25f);
            if (!string.IsNullOrEmpty(itemReward))
            {
                IUHCombatFloatingText.Spawn(transform.position + Vector3.up * 1.8f, $"✨ Nhận: {itemReward}", new Color(0.3f, 0.9f, 1f), 1.0f);
            }
        }
    }
}

