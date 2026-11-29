using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IUHCampus.Guardian.Match3
{
    /// <summary>
    /// Drives one Match-3 duel: board input → <see cref="Match3CombatRules"/> → HUD, popups and
    /// the 3D <see cref="Match3BattleStage"/>. Balance lives in the rules and the encounter.
    /// </summary>
    public class Match3CombatManager : MonoBehaviour
    {
        public static Match3CombatManager Instance { get; private set; }
        public event System.Action<IUHMonsterEncounter, bool> CombatFinished;

        [Header("References")]
        [SerializeField] private Match3BoardView m_BoardView;
        [SerializeField] private Match3BattleStage m_Stage;

        [Header("Balance (boss values are overridden by the encounter)")]
        [SerializeField] private Match3CombatConfig m_Config = new Match3CombatConfig();
        [SerializeField] private float m_CombatDuration = 90f;
        [SerializeField, Min(0f)] private float m_MonsterHpScale = 0.6f;
        [SerializeField, Min(0f)] private float m_MonsterDamageScale = 0.7f;
        [SerializeField, Min(0f)] private float m_ExtraCombatSeconds = 30f;
        [SerializeField] private string m_PlayerName = "SINH VIÊN IUH";

        [Header("HUD - Player (left)")]
        [SerializeField] private Text m_PlayerNameText;
        [SerializeField] private Image m_PlayerHpFill;
        [SerializeField] private Text m_PlayerHpText;
        [SerializeField] private Image m_PlayerShieldFill;
        [SerializeField] private Text m_PlayerShieldText;
        [SerializeField] private Image m_PlayerEnergyFill;
        [SerializeField] private Text m_PlayerEnergyText;

        [Header("HUD - Monster (right)")]
        [SerializeField] private Text m_BossNameText;
        [SerializeField] private Image m_BossHpFill;
        [SerializeField] private Text m_BossHpText;
        [SerializeField] private Text m_BossIntentText;

        [Header("HUD - Center")]
        [SerializeField] private Text m_ComboText;
        [SerializeField] private RectTransform m_PlayerPopupAnchor;
        [SerializeField] private RectTransform m_BossPopupAnchor;
        [SerializeField] private Button m_SkillButton;
        [SerializeField] private Text m_SkillButtonText;
        [SerializeField] private Text m_TimerText;
        [SerializeField] private Image m_TimerFill;

        [Header("Modals")]
        [SerializeField] private GameObject m_VictoryModal;
        [SerializeField] private Text m_VictoryTitleText;
        [SerializeField] private Text m_VictoryDescText;
        [SerializeField] private Text m_VictoryRewardsText;
        [SerializeField] private GameObject m_DefeatModal;
        [SerializeField] private Text m_DefeatDescText;
        [SerializeField] private Button m_BtnRetryVictory;
        [SerializeField] private Button m_BtnRetryDefeat;
        [SerializeField] private Button m_BtnCloseVictory;
        [SerializeField] private Button m_BtnFleeDefeat;

        private static readonly Color DamageColor = new Color(1f, 0.62f, 0.2f);
        private static readonly Color HurtColor = new Color(1f, 0.3f, 0.35f);
        private static readonly Color ShieldColor = new Color(0.45f, 0.8f, 1f);
        private static readonly Color HealColor = new Color(0.4f, 0.95f, 0.55f);
        private static readonly Color EnergyColor = new Color(1f, 0.85f, 0.25f);
        private static readonly Color PurifyColor = new Color(0.8f, 0.6f, 1f);

        private IUHMonsterEncounter m_CurrentEncounter;
        private int m_BaseDmgPerSword;
        private int m_BaseShieldPerTile;
        private int m_BasePlayerMaxHp;
        private Match3CombatRules m_Rules;
        private float m_RemainingTime;
        private bool m_IsCombatActive;
        private bool m_OutcomeReported;
        private bool m_VictoryRewardProcessed;
        private bool m_VictoryRewardClaimed;
        private bool m_VictoryRewardAlreadyClaimed;
        private bool m_IsResolving;
        private bool m_UsingStage;
        // True from StartNewCombat until the fight is closed, including while the arena loads.
        private bool m_IsEngaged;
        private GameObject m_BattleStartIntro;
        private readonly List<RectTransform> m_RevealRects = new List<RectTransform>();
        private readonly List<Vector2> m_RevealHomes = new List<Vector2>();
        private int m_LastExitFrame = -1;
        public bool BlocksExplorationInput => m_IsEngaged || m_LastExitFrame == Time.frameCount;
        private float m_ComboTextTimer;

        private float m_ShownPlayerHp;
        private float m_ShownBossHp;
        private Image m_SkillIconImage;

        public bool IsCombatActive => m_IsCombatActive;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(gameObject); return; }

            m_BaseDmgPerSword = m_Config.DmgPerSword;
            m_BaseShieldPerTile = m_Config.ShieldPerTile;
            m_BasePlayerMaxHp = m_Config.PlayerMaxHp;

            if (m_SkillButton != null)
            {
                m_SkillButton.onClick.AddListener(OnSkillButtonClicked);
                EnsureSkillIcon();
            }
            if (m_BtnRetryVictory != null) m_BtnRetryVictory.onClick.AddListener(RetryCombat);
            if (m_BtnRetryDefeat != null) m_BtnRetryDefeat.onClick.AddListener(RetryCombat);
            if (m_BtnCloseVictory != null) m_BtnCloseVictory.onClick.AddListener(OnCloseVictoryClicked);
            if (m_BtnFleeDefeat != null) m_BtnFleeDefeat.onClick.AddListener(Flee);
            if (m_Stage == null) m_Stage = GetComponent<Match3BattleStage>();
        }

        private void Start()
        {
            if (m_BoardView != null)
            {
                m_BoardView.OnStepResolved += HandleCascadeStep;
                m_BoardView.OnTurnCompleted += HandlePlayerTurnCompleted;
            }

            // Only hide when nobody asked for a fight. Start runs one frame after the encounter
            // enables us, while the arena is still loading, so m_IsCombatActive is not enough here.
            if (!m_IsEngaged)
            {
                if (m_BoardView != null) m_BoardView.gameObject.SetActive(false);
                gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (m_BoardView != null)
            {
                m_BoardView.OnStepResolved -= HandleCascadeStep;
                m_BoardView.OnTurnCompleted -= HandlePlayerTurnCompleted;
            }
        }

        public void SetActiveEncounter(IUHMonsterEncounter encounter)
        {
            m_CurrentEncounter = encounter;
            if (encounter == null) return;

            m_Config.BossMaxHp = ScaleMonsterHp(encounter.MonsterHp);
            m_Config.BossMinDmg = ScaleMonsterDamage(encounter.BossMinDmg);
            m_Config.BossMaxDmg = Mathf.Max(m_Config.BossMinDmg, ScaleMonsterDamage(encounter.BossMaxDmg));
            m_CombatDuration = encounter.CombatDuration + m_ExtraCombatSeconds;
        }

        internal int ScaleMonsterHp(int hp) => Mathf.Max(1, Mathf.RoundToInt(hp * m_MonsterHpScale));

        internal int ScaleMonsterDamage(int damage) => Mathf.Max(1, Mathf.RoundToInt(damage * m_MonsterDamageScale));

        public void StartNewCombat()
        {
            if (m_IsEngaged)
            {
                Debug.LogWarning("[IUH Guardian] StartNewCombat ignored: a fight is already in progress.");
                return;
            }
            m_OutcomeReported = false;
            m_VictoryRewardProcessed = false;
            m_VictoryRewardClaimed = false;
            m_VictoryRewardAlreadyClaimed = false;
            StopAllCoroutines();
            ClearBattleStartIntro();
            RestoreHudLayout();
            m_IsEngaged = true;
            gameObject.SetActive(true);
            EnsureInCombatExitButton();
            StartCoroutine(BeginCombatRoutine());
        }

        private void RetryCombat()
        {
            if (m_OutcomeReported && !m_IsCombatActive)
                m_IsEngaged = false;
            StartNewCombat();
        }

        private void EnsureInCombatExitButton()
        {
            Transform hudParent = m_VictoryModal != null ? m_VictoryModal.transform.parent : transform;
            if (hudParent != null && hudParent.Find("Btn_InCombat_Flee") == null)
            {
                Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") 
                    ?? Resources.GetBuiltinResource<Font>("Arial.ttf")
                    ?? Font.CreateDynamicFontFromOSFont("Helvetica", 14)
                    ?? Font.CreateDynamicFontFromOSFont("Arial", 14);

                GameObject fleeBtnGO = new GameObject("Btn_InCombat_Flee", typeof(RectTransform), typeof(Image), typeof(Button), typeof(IUHCampus.UI.IUHButtonFeedback));
                fleeBtnGO.transform.SetParent(hudParent, false);
                var rt = fleeBtnGO.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(1f, 1f); rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(-25f, -25f);
                rt.sizeDelta = new Vector2(140f, 48f);

                var img = fleeBtnGO.GetComponent<Image>();
                img.color = new Color(0.85f, 0.15f, 0.2f, 0.92f);
                img.raycastTarget = true;

                GameObject txtGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
                txtGO.transform.SetParent(fleeBtnGO.transform, false);
                var txtRt = txtGO.GetComponent<RectTransform>();
                txtRt.anchorMin = Vector2.zero; txtRt.anchorMax = Vector2.one; txtRt.sizeDelta = Vector2.zero;
                var txt = txtGO.GetComponent<Text>();
                txt.font = font; txt.text = "✕ THOÁT TRẬN"; txt.fontSize = 14; txt.fontStyle = FontStyle.Bold;
                txt.alignment = TextAnchor.MiddleCenter; txt.color = Color.white;
                txt.raycastTarget = false;

                fleeBtnGO.GetComponent<Button>().onClick.AddListener(Flee);
            }
        }

        private void ApplyPlayerUpgradeStats()
        {
            var inventory = IUHGuardianInventory.Instance;
            m_Config.DmgPerSword = inventory != null ? inventory.GetSwordDamage() : m_BaseDmgPerSword;
            m_Config.ShieldPerTile = inventory != null ? inventory.GetShieldValue() : m_BaseShieldPerTile;
            m_Config.PlayerMaxHp = inventory != null ? inventory.GetMaxHp() : m_BasePlayerMaxHp;
        }

        private IEnumerator BeginCombatRoutine()
        {
            ApplyPlayerUpgradeStats();
            m_Rules = new Match3CombatRules(m_Config);
            m_ShownPlayerHp = m_Rules.PlayerHp;
            m_ShownBossHp = m_Rules.BossHp;
            m_RemainingTime = m_CombatDuration;
            m_IsCombatActive = false;
            m_IsResolving = false;
            m_ComboTextTimer = 0f;

            if (m_VictoryModal != null) m_VictoryModal.SetActive(false);
            if (m_DefeatModal != null) m_DefeatModal.SetActive(false);
            if (m_ComboText != null) m_ComboText.gameObject.SetActive(false);
            ClearPopups(m_PlayerPopupAnchor);
            ClearPopups(m_BossPopupAnchor);
            if (m_PlayerNameText != null) m_PlayerNameText.text = m_PlayerName;
            if (m_BossNameText != null) m_BossNameText.text = m_CurrentEncounter != null ? m_CurrentEncounter.MonsterName : "DATA MONSTER";

            UpdateAllUI();
            UpdateTimerDisplay();

            // The board is built while the screen is black, so it appears together with the arena.
            var model = new Match3BoardModel();
            model.Initialize();
            if (m_BoardView != null)
            {
                m_BoardView.gameObject.SetActive(true);
                m_BoardView.InputLocked = true;
                m_BoardView.Initialize(model);
            }

            // Keep the HUD and board hidden until the screen is black, so they never show over the campus.
            SetHudVisible(false);
            yield return EnterStage();
            yield return PlayBattleStartIntro();
            yield return RevealHud();

            LockBoard(false);
            m_IsCombatActive = true;
            UpdateAllUI();
        }

        /// <summary>Leave the fight without winning (Esc, or the defeat modal's button).</summary>
        public void Flee()
        {
            ReportOutcome(false);
            StopAllCoroutines();
            m_IsCombatActive = false;
            m_IsEngaged = false;
            m_LastExitFrame = Time.frameCount;
            ClearBattleStartIntro();
            RestoreHudLayout();
            ExitStage();
            if (m_BoardView != null) m_BoardView.gameObject.SetActive(false);
            if (m_VictoryModal != null) m_VictoryModal.SetActive(false);
            if (m_DefeatModal != null) m_DefeatModal.SetActive(false);

            // Khôi phục UI điều khiển Mobile và camera khi thoát
            if (IUHCampus.UI.IUHMobileControlsUI.Instance != null)
            {
                IUHCampus.UI.IUHMobileControlsUI.Instance.CheckPlatformVisibility();
            }

            var mainCam = Camera.main ?? GameObject.Find("MainCamera")?.GetComponent<Camera>();
            if (mainCam != null) mainCam.gameObject.SetActive(true);

            if (m_CurrentEncounter != null) m_CurrentEncounter.OnCombatDefeat();
            else gameObject.SetActive(false);
        }

        private void Update()
        {
            if (m_Rules == null) return;

            AnimateBars();

            if (m_ComboTextTimer > 0f)
            {
                m_ComboTextTimer -= Time.deltaTime;
                if (m_ComboTextTimer <= 0f && m_ComboText != null) m_ComboText.gameObject.SetActive(false);
            }

            if (!m_IsCombatActive || m_IsResolving) return;

            m_RemainingTime -= Time.deltaTime;
            if (m_RemainingTime <= 0f)
            {
                m_RemainingTime = 0f;
                m_Rules.TimeOut();
                StartCoroutine(DefeatRoutine("⏱️ HẾT THỜI GIAN!\nData Monster đã quá tải và chiếm quyền hệ thống."));
            }
            UpdateTimerDisplay();
        }

        private void HandleCascadeStep(CascadeStep step)
        {
            if (!m_IsCombatActive || m_Rules == null) return;

            StepResult r = m_Rules.ApplyStep(step);

            if (r.Damage > 0)
            {
                if (m_Stage != null && m_UsingStage) m_Stage.PlayWorldEffect(step.ComboIndex >= 1 || step.HasMegaBomb ? IUHCombatWorldVfx.Skill : IUHCombatWorldVfx.MonsterHit);
                Popup(m_BossPopupAnchor, $"-{r.Damage}", DamageColor, r.Multiplier > 1.01f ? 52 : 42);
                if (m_Stage != null && m_UsingStage) { m_Stage.PlayPlayerAttack(); m_Stage.PlayMonsterHit(); }
            }
            if (r.IntentReduced > 0) Popup(m_BossPopupAnchor, $"Thanh tẩy -{r.IntentReduced}", PurifyColor, 30, 60f);
            if (r.ShieldGained > 0) Popup(m_PlayerPopupAnchor, $"+{r.ShieldGained} Giáp", ShieldColor, 32);
            if (r.Healed > 0) Popup(m_PlayerPopupAnchor, $"+{r.Healed} HP", HealColor, 34, 40f);
            if (r.EnergyGained > 0) Popup(m_PlayerPopupAnchor, $"+{r.EnergyGained} Nộ", EnergyColor, 28, 80f);

            if (step.ComboIndex >= 1 && m_ComboText != null)
            {
                m_ComboText.gameObject.SetActive(true);
                m_ComboText.text = $"COMBO x{step.ComboIndex + 1}  (×{r.Multiplier:0.##})";
                m_ComboTextTimer = 1.2f;
                StartCoroutine(Punch(m_ComboText.rectTransform));
            }

            UpdateAllUI();
        }

        private void HandlePlayerTurnCompleted()
        {
            if (!m_IsCombatActive || m_Rules == null) return;
            StartCoroutine(BossTurnRoutine());
        }

        private IEnumerator BossTurnRoutine()
        {
            if (m_Rules.Outcome == CombatOutcome.Victory)
            {
                yield return VictoryRoutine();
                yield break;
            }

            m_IsResolving = true;
            LockBoard(true);

            yield return new WaitForSeconds(0.35f);

            bool charged = m_Rules.IsBossCharging;
            if (m_Stage != null && m_UsingStage) { m_Stage.PlayMonsterAttack(charged); m_Stage.PlayPlayerHit(); }
            yield return new WaitForSeconds(0.14f);

            BossTurnResult turn = m_Rules.ResolveBossTurn();
            if (turn.Damage > 0 && m_Stage != null && m_UsingStage) m_Stage.PlayWorldEffect(IUHCombatWorldVfx.PlayerHit);
            if (turn.Blocked > 0) Popup(m_PlayerPopupAnchor, $"Chặn {turn.Blocked}", ShieldColor, 30, 50f);
            if (turn.Damage > 0) Popup(m_PlayerPopupAnchor, $"-{turn.Damage}", HurtColor, charged ? 54 : 44);
            UpdateAllUI();

            if (m_Rules.Outcome == CombatOutcome.Defeat)
            {
                yield return DefeatRoutine("Data Monster đã áp đảo lá chắn của bạn!\nHãy thử lại để thanh tẩy khu vực.");
                yield break;
            }

            yield return new WaitForSeconds(0.3f);
            m_IsResolving = false;
            LockBoard(false);
            UpdateAllUI();
        }

        private void OnSkillButtonClicked()
        {
            if (!m_IsCombatActive || m_Rules == null || m_IsResolving) return;
            if (m_BoardView != null && m_BoardView.IsBusy) return;

            int dmg = m_Rules.CastSkill();
            if (dmg <= 0) return;

            if (m_Stage != null && m_UsingStage) m_Stage.PlayWorldEffect(IUHCombatWorldVfx.Skill);
            Popup(m_BossPopupAnchor, $"⚡ -{dmg}", EnergyColor, 60);
            if (m_Stage != null && m_UsingStage) { m_Stage.PlayPlayerAttack(); m_Stage.PlayMonsterHit(); }
            UpdateAllUI();

            // The skill is a free action: the boss only acts after a swap.
            if (m_Rules.Outcome == CombatOutcome.Victory) StartCoroutine(VictoryRoutine());
        }

        private IEnumerator VictoryRoutine()
        {
            ReportOutcome(true);
            m_IsCombatActive = false;
            m_IsResolving = true;
            LockBoard(true);
            UpdateAllUI();

            if (m_Stage != null && m_UsingStage) m_Stage.PlayWorldEffect(IUHCombatWorldVfx.Defeat);
            if (m_Stage != null && m_UsingStage) yield return m_Stage.PlayMonsterDefeat();
            else yield return new WaitForSeconds(0.4f);

            if (m_CurrentEncounter != null)
            {
                ClaimCurrentVictoryReward();
                if (m_VictoryTitleText != null) m_VictoryTitleText.text = $"🏆 ĐÃ ĐÁNH BẠI {m_CurrentEncounter.MonsterName.ToUpper()}!";
                if (m_VictoryDescText != null) m_VictoryDescText.text = $"Còn {m_Rules.PlayerHp}/{m_Config.PlayerMaxHp} HP. Khu vực đã được thanh tẩy!";
                if (m_VictoryRewardsText != null)
                    m_VictoryRewardsText.text = m_CurrentEncounter.GetRewardsFormatted(
                        m_VictoryRewardClaimed, m_VictoryRewardAlreadyClaimed);
            }
            if (m_VictoryModal != null) m_VictoryModal.SetActive(true);
        }

        private void ClaimCurrentVictoryReward()
        {
            if (m_VictoryRewardProcessed) return;
            m_VictoryRewardProcessed = true;
            var inventory = IUHGuardianInventory.Instance;
            m_VictoryRewardAlreadyClaimed = inventory != null &&
                inventory.HasClaimedMilestone(m_CurrentEncounter.MilestoneId);
            m_VictoryRewardClaimed = m_CurrentEncounter.ClaimVictoryReward();
        }

        private IEnumerator DefeatRoutine(string reason)
        {
            ReportOutcome(false);
            m_IsCombatActive = false;
            m_IsResolving = true;
            LockBoard(true);
            UpdateAllUI();
            yield return new WaitForSeconds(0.4f);

            if (m_DefeatDescText != null && !string.IsNullOrEmpty(reason)) m_DefeatDescText.text = reason;
            if (m_DefeatModal != null) m_DefeatModal.SetActive(true);
        }

        private void ReportOutcome(bool won)
        {
            if (m_OutcomeReported) return;
            m_OutcomeReported = true;
            CombatFinished?.Invoke(m_CurrentEncounter, won);
        }

        private void OnCloseVictoryClicked()
        {
            m_IsEngaged = false;
            m_LastExitFrame = Time.frameCount;
            ClearBattleStartIntro();
            RestoreHudLayout();
            ExitStage();
            if (m_BoardView != null) m_BoardView.gameObject.SetActive(false);
            if (m_VictoryModal != null) m_VictoryModal.SetActive(false);
            if (m_DefeatModal != null) m_DefeatModal.SetActive(false);

            // Khôi phục UI điều khiển Mobile và camera khi kết thúc trận
            if (IUHCampus.UI.IUHMobileControlsUI.Instance != null)
            {
                IUHCampus.UI.IUHMobileControlsUI.Instance.CheckPlatformVisibility();
            }

            var mainCam = Camera.main ?? GameObject.Find("MainCamera")?.GetComponent<Camera>();
            if (mainCam != null) mainCam.gameObject.SetActive(true);

            if (m_CurrentEncounter != null) m_CurrentEncounter.OnCombatVictory();
            else gameObject.SetActive(false);
        }

        private IEnumerator EnterStage()
        {
            m_UsingStage = false;
            if (m_Stage == null || m_CurrentEncounter == null) yield break;

            Transform player = m_CurrentEncounter.PlayerTransform;
            // The encounter falls back to the camera when no student exists; there is nothing to copy then.
            if (player != null && player.GetComponent<Camera>() != null) player = null;

            yield return m_Stage.Enter(player, m_CurrentEncounter.transform);
            m_UsingStage = m_Stage.IsActive;
        }

        private void ExitStage()
        {
            if (m_Stage != null) m_Stage.Exit();
            m_UsingStage = false;
        }

        private void SetHudVisible(bool visible)
        {
            GameObject fade = m_Stage != null ? m_Stage.FadeOverlayObject : null;
            foreach (Transform child in transform)
            {
                if (fade != null && child.gameObject == fade) continue;
                var group = child.GetComponent<CanvasGroup>();
                if (group == null) group = child.gameObject.AddComponent<CanvasGroup>();
                group.alpha = visible ? 1f : 0f;
                group.interactable = visible;
                group.blocksRaycasts = visible;
            }
        }

        private IEnumerator RevealHud()
        {
            RestoreHudLayout();
            var groups = new List<CanvasGroup>();
            var offsets = new List<Vector2>();
            var delays = new List<float>();
            GameObject fade = m_Stage != null ? m_Stage.FadeOverlayObject : null;
            foreach (Transform child in transform)
            {
                if (child.gameObject == fade || child.gameObject == m_BattleStartIntro) continue;
                var rect = child as RectTransform;
                if (rect == null || !child.gameObject.activeSelf) continue;
                var group = child.GetComponent<CanvasGroup>();
                if (group == null) group = child.gameObject.AddComponent<CanvasGroup>();
                m_RevealRects.Add(rect); m_RevealHomes.Add(rect.anchoredPosition);
                groups.Add(group);
                bool top = child.name == "TopHUD";
                offsets.Add(new Vector2(0, top ? 18f : -28f));
                delays.Add(top ? 0f : .06f);
                group.alpha = 0f; group.interactable = false; group.blocksRaycasts = false;
            }

            const float duration = .45f;
            for (float elapsed = 0; elapsed < duration + .06f; elapsed += Time.unscaledDeltaTime)
            {
                for (int i = 0; i < m_RevealRects.Count; i++)
                {
                    float k = Mathf.Clamp01((elapsed - delays[i]) / duration);
                    // Smooth opacity and ease-out travel, without overshoot on the board.
                    groups[i].alpha = Mathf.SmoothStep(0f, 1f, k);
                    float travel = 1f - Mathf.Pow(1f - k, 3f);
                    m_RevealRects[i].anchoredPosition = m_RevealHomes[i] + offsets[i] * (1f - travel);
                }
                yield return null;
            }
            RestoreHudLayout();
            SetHudVisible(true);
        }

        private void RestoreHudLayout()
        {
            for (int i = 0; i < m_RevealRects.Count; i++)
                if (m_RevealRects[i] != null) m_RevealRects[i].anchoredPosition = m_RevealHomes[i];
            m_RevealRects.Clear(); m_RevealHomes.Clear();
        }

        private IEnumerator PlayBattleStartIntro()
        {
            m_BattleStartIntro = new GameObject("BattleStartIntro", typeof(RectTransform), typeof(CanvasGroup));
            var root = m_BattleStartIntro.GetComponent<RectTransform>();
            root.SetParent(transform, false);
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            root.SetAsLastSibling();
            var group = root.GetComponent<CanvasGroup>();
            group.blocksRaycasts = true;
            Font font = m_ComboText != null ? m_ComboText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var battle = CreateIntroWord(root, "BATTLE", -165f, font, new Color(0.35f, 0.9f, 1f));
            var start = CreateIntroWord(root, "START", 165f, font, new Color(1f, 0.8f, 0.2f));
            yield return new WaitForSecondsRealtime(0.4f);
            const float duration = 0.65f;
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / duration);
                float slide = Mathf.SmoothStep(0, 1, k) * 500f;
                battle.anchoredPosition = new Vector2(-165f - slide, 0);
                start.anchoredPosition = new Vector2(165f + slide, 0);
                group.alpha = 1f - k;
                yield return null;
            }
            ClearBattleStartIntro();
        }

        private static RectTransform CreateIntroWord(Transform parent, string word, float x, Font font, Color color)
        {
            var go = new GameObject(word, typeof(RectTransform), typeof(Text), typeof(Outline));
            var rect = go.GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(330, 120); rect.anchoredPosition = new Vector2(x, 0);
            var text = go.GetComponent<Text>(); text.text = word; text.font = font;
            text.fontSize = 72; text.fontStyle = FontStyle.BoldAndItalic;
            text.alignment = TextAnchor.MiddleCenter; text.color = color; text.raycastTarget = false;
            go.GetComponent<Outline>().effectColor = new Color(0.03f, 0.03f, 0.12f, 1);
            return rect;
        }

        private void ClearBattleStartIntro()
        {
            if (m_BattleStartIntro != null) { m_BattleStartIntro.SetActive(false); Destroy(m_BattleStartIntro); }
            m_BattleStartIntro = null;
        }

        private void LockBoard(bool locked)
        {
            if (m_BoardView != null) m_BoardView.InputLocked = locked;
        }

        private void AnimateBars()
        {
            float k = 1f - Mathf.Exp(-8f * Time.deltaTime);
            m_ShownPlayerHp = Mathf.Lerp(m_ShownPlayerHp, m_Rules.PlayerHp, k);
            m_ShownBossHp = Mathf.Lerp(m_ShownBossHp, m_Rules.BossHp, k);

            if (m_PlayerHpFill != null) m_PlayerHpFill.fillAmount = m_ShownPlayerHp / Mathf.Max(1, m_Config.PlayerMaxHp);
            if (m_BossHpFill != null) m_BossHpFill.fillAmount = m_ShownBossHp / Mathf.Max(1, m_Config.BossMaxHp);
        }

        private void UpdateTimerDisplay()
        {
            if (m_TimerText != null)
            {
                int totalSec = Mathf.CeilToInt(m_RemainingTime);
                m_TimerText.text = $"⏱️ {totalSec / 60:00}:{totalSec % 60:00}";
                m_TimerText.color = m_RemainingTime <= 10f ? HurtColor : m_RemainingTime <= 20f ? EnergyColor : Color.white;
            }

            if (m_TimerFill != null)
            {
                float ratio = m_CombatDuration > 0 ? Mathf.Clamp01(m_RemainingTime / m_CombatDuration) : 0f;
                m_TimerFill.fillAmount = ratio;
                m_TimerFill.color = ratio <= 0.2f ? HurtColor : ratio <= 0.45f ? EnergyColor : new Color(0.2f, 0.75f, 1f);
            }
        }

        private void UpdateAllUI()
        {
            if (m_Rules == null) return;
            var c = m_Config;

            if (m_PlayerHpText != null) m_PlayerHpText.text = $"HP {m_Rules.PlayerHp}";
            if (m_PlayerShieldFill != null) m_PlayerShieldFill.fillAmount = Mathf.Clamp01((float)m_Rules.PlayerShield / Mathf.Max(1, m_Rules.BossIntent));
            if (m_PlayerShieldText != null) m_PlayerShieldText.text = m_Rules.PlayerShield > 0 ? $"🛡 {m_Rules.PlayerShield}" : "";
            if (m_PlayerEnergyFill != null) m_PlayerEnergyFill.fillAmount = (float)m_Rules.PlayerEnergy / Mathf.Max(1, c.PlayerMaxEnergy);
            if (m_PlayerEnergyText != null) m_PlayerEnergyText.text = $"⚡ {m_Rules.PlayerEnergy}/{c.PlayerMaxEnergy}";

            if (m_BossHpText != null) m_BossHpText.text = $"HP {m_Rules.BossHp}";
            if (m_BossIntentText != null)
            {
                if (m_Rules.IsOver)
                {
                    m_BossIntentText.text = "";
                }
                else if (m_Rules.IsBossCharging)
                {
                    m_BossIntentText.text = $"⚠ ĐANG TÍCH TỤ: {m_Rules.BossIntent} DMG";
                    m_BossIntentText.color = HurtColor;
                }
                else
                {
                    m_BossIntentText.text = $"Ý định: tấn công {m_Rules.BossIntent} DMG";
                    m_BossIntentText.color = EnergyColor;
                }
            }

            if (m_SkillButton != null)
            {
                EnsureSkillIcon();
                bool canCast = m_IsCombatActive && !m_IsResolving && m_Rules.CanCastSkill && (m_BoardView == null || !m_BoardView.IsBusy);
                m_SkillButton.interactable = canCast;
                if (m_SkillButtonText != null)
                {
                    m_SkillButtonText.text = m_Rules.CanCastSkill ? $"TUNG SKILL ({c.SkillDamage} DMG)" : $"Nộ {m_Rules.PlayerEnergy}/{c.PlayerMaxEnergy}";
                }
                if (m_SkillIconImage != null)
                {
                    m_SkillIconImage.color = canCast ? Color.white : new Color(1f, 1f, 1f, 0.35f);
                }
            }
        }

        private void EnsureSkillIcon()
        {
            if (m_SkillIconImage != null || m_SkillButton == null) return;

            IUHIconSet icons = IUHIconSet.Load();
            if (icons == null || icons.skill == null) return;

            Transform existing = m_SkillButton.transform.Find("SkillIcon");
            GameObject iconGo;
            if (existing != null)
            {
                iconGo = existing.gameObject;
                m_SkillIconImage = iconGo.GetComponent<Image>() ?? iconGo.AddComponent<Image>();
            }
            else
            {
                iconGo = new GameObject("SkillIcon", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(m_SkillButton.transform, false);
                m_SkillIconImage = iconGo.GetComponent<Image>();
            }

            m_SkillIconImage.sprite = icons.skill;
            m_SkillIconImage.preserveAspect = true;
            m_SkillIconImage.raycastTarget = false;

            var btnRt = m_SkillButton.GetComponent<RectTransform>();
            float btnHeight = btnRt != null && btnRt.rect.height > 1f ? btnRt.rect.height : (btnRt != null && btnRt.sizeDelta.y > 1f ? btnRt.sizeDelta.y : 60f);
            float iconSize = Mathf.Round(btnHeight * 0.8f);

            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.sizeDelta = new Vector2(iconSize, iconSize);
            iconRt.anchoredPosition = new Vector2(10f, 0f);

            if (m_SkillButtonText != null)
            {
                var textRt = m_SkillButtonText.rectTransform;
                textRt.anchorMin = Vector2.zero;
                textRt.anchorMax = Vector2.one;
                textRt.offsetMin = new Vector2(iconSize + 16f, 0f);
                textRt.offsetMax = new Vector2(-10f, 0f);
            }
        }

        private void Popup(RectTransform anchor, string text, Color color, int size, float yOffset = 0f)
        {
            if (anchor == null) return;
            Font font = m_ComboText != null ? m_ComboText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var go = new GameObject("Popup", typeof(RectTransform), typeof(Text), typeof(Outline));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(anchor, false);
            rt.sizeDelta = new Vector2(420f, 80f);
            rt.anchoredPosition = new Vector2(Random.Range(-40f, 40f), yOffset);

            var t = go.GetComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            go.GetComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);

            StartCoroutine(FloatAndFade(rt, t));
        }

        private static void ClearPopups(RectTransform anchor)
        {
            if (anchor == null) return;
            for (int i = anchor.childCount - 1; i >= 0; i--) Destroy(anchor.GetChild(i).gameObject);
        }

        private static IEnumerator FloatAndFade(RectTransform rt, Text t)
        {
            const float duration = 0.9f;
            Vector2 start = rt.anchoredPosition;
            Color c = t.color;
            for (float time = 0f; time < duration && rt != null; time += Time.deltaTime)
            {
                float k = time / duration;
                rt.anchoredPosition = start + new Vector2(0f, 90f * k);
                rt.localScale = Vector3.one * (k < 0.15f ? Mathf.Lerp(0.6f, 1.15f, k / 0.15f) : 1f);
                c.a = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
                t.color = c;
                yield return null;
            }
            if (rt != null) Destroy(rt.gameObject);
        }

        private static IEnumerator Punch(RectTransform rt)
        {
            for (float time = 0f; time < 0.2f; time += Time.deltaTime)
            {
                rt.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, time / 0.2f);
                yield return null;
            }
            rt.localScale = Vector3.one;
        }
    }
}
