using IUHCampus.Core;
using IUHCampus.Guardian.Basketball;
using IUHCampus.Guardian.FestivalBooth;
using IUHCampus.Guardian.FountainFishing;
using IUHCampus.Guardian.Match3;
using IUHCampus.Guardian.SkyRaid;
using StarterAssets;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace IUHCampus.Guardian.PenaltyKick
{
    /// <summary>
    /// 1v1 Campus Penalty pitch opposite the basketball court: 5 shots against a moving
    /// Drone/Mascot goalkeeper. Stand in PenaltySpot and press [E] (or tap prompt) to play.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IUHPenaltyPitch : MonoBehaviour
    {
        private const string BestKey = "IUH_PENALTY_BEST";

        [SerializeField] private Transform m_PenaltySpot;
        [SerializeField] private Transform m_GoalCenter;
        [SerializeField] private Transform m_Goalkeeper;
        [SerializeField] private float m_SpotRadius = 2.0f;
        [SerializeField] private float m_FlightSeconds = 0.75f;
        [SerializeField] private Material m_BallMaterial;

        private static int s_ActiveCount;
        private static int s_LastExitFrame = -1;

        public static bool BlocksExplorationInput => s_ActiveCount > 0 || s_LastExitFrame == Time.frameCount;

        public bool IsActive { get; private set; }
        public PenaltyPhase CurrentPhase { get; private set; } = PenaltyPhase.Idle;
        public int ShotIndex { get; private set; }
        public int Goals { get; private set; }
        public PenaltyOutcome LastOutcome { get; private set; }

        private Transform m_Player;
        private Transform m_RightUpperLeg;
        private Transform m_RightLowerLeg;
        private float m_KickPoseUntil;
        private ThirdPersonController m_Controller;
        private bool m_ControllerWasEnabled;
        private PenaltyPitchHUD m_HUD;
        private GameObject m_Ball;
        private Vector3 m_KeeperBaseLocalPos;
        private readonly bool?[] m_Results = new bool?[PenaltyRules.ShotsPerRound];
        private float m_PhaseStart;
        private float m_AimT = 0.5f;
        private float m_PowerT = 0.5f;
        private float m_FlightT;
        private Vector3 m_BallStart;
        private Vector3 m_BallEnd;
        private Vector3 m_BounceVel;
        private float m_BounceElapsed;
        private bool m_IsBouncing;
        private int m_LastActionFrame = -1;

        public void Configure(Transform penaltySpot, Transform goalCenter, Transform goalkeeper)
        {
            m_PenaltySpot = penaltySpot;
            m_GoalCenter = goalCenter;
            m_Goalkeeper = goalkeeper;
            if (m_Goalkeeper != null) m_KeeperBaseLocalPos = m_Goalkeeper.localPosition;
        }

        private void Awake()
        {
            m_HUD = PenaltyPitchHUD.Create();
            m_HUD.OnPromptClicked += HandlePromptClick;
            m_HUD.OnActionClicked += HandleActionInput;
            m_HUD.OnExitClicked += Exit;
            if (m_Goalkeeper != null) m_KeeperBaseLocalPos = m_Goalkeeper.localPosition;
        }

        private void OnDestroy()
        {
            if (IsActive) Exit();
            if (m_HUD != null)
            {
                m_HUD.OnPromptClicked -= HandlePromptClick;
                m_HUD.OnActionClicked -= HandleActionInput;
                m_HUD.OnExitClicked -= Exit;
                Destroy(m_HUD.gameObject);
            }
            if (m_Ball != null) Destroy(m_Ball);
        }

        private void Update()
        {
            if (m_Goalkeeper != null)
            {
                float offsetX = PenaltyRules.KeeperOffsetX(Time.time, Goals);
                m_Goalkeeper.localPosition = m_KeeperBaseLocalPos + new Vector3(offsetX, 0f, 0f);
            }

            if (!IsActive)
            {
                UpdateProximityPrompt();
                return;
            }

            if (m_Player != null && !InSpot(m_Player, 2.2f))
            {
                Exit();
                return;
            }

            if (WasEscapePressed())
            {
                Exit();
                return;
            }

            UpdateActiveRound();
        }

        private void UpdateProximityPrompt()
        {
            if (m_HUD == null) return;
            if (m_Player == null)
            {
                var found = GameObject.FindGameObjectWithTag("Player");
                if (found != null) m_Player = found.transform;
            }

            bool show = m_Player != null && !OtherActivityRunning() && InSpot(m_Player);
            m_HUD.SetPrompt(show);
            if (show && WasInteractPressed())
            {
                TryStart(m_Player);
            }
        }

        private void HandlePromptClick()
        {
            if (!IsActive && m_Player != null) TryStart(m_Player);
        }

        public bool TryStart(Transform player)
        {
            if (IsActive || m_GoalCenter == null || OtherActivityRunning() || !InSpot(player)) return false;

            m_Player = player;
            IsActive = true;
            s_ActiveCount++;
            ShotIndex = 1;
            Goals = 0;
            CacheLegBones(player);
            for (int i = 0; i < m_Results.Length; i++) m_Results[i] = null;

            m_Controller = player.GetComponent<ThirdPersonController>();
            if (m_Controller != null)
            {
                m_ControllerWasEnabled = m_Controller.enabled;
                m_Controller.ResetMotion();
                m_Controller.enabled = false;
            }

            Vector3 toGoal = m_GoalCenter.position - player.position;
            toGoal.y = 0f;
            if (toGoal.sqrMagnitude > 0.01f)
            {
                player.rotation = Quaternion.LookRotation(toGoal);
                if (m_Controller != null) m_Controller.SetCameraOrientation(toGoal.normalized + Vector3.down * 0.06f);
            }

            m_HUD.SetPrompt(false);
            m_HUD.ShowGame(true);
            m_HUD.UpdateScoreboard(ShotIndex, Goals, PlayerPrefs.GetInt(BestKey, 0), m_Results);
            BeginAim();
            return true;
        }

        public void Exit()
        {
            if (!IsActive) return;
            IsActive = false;
            s_ActiveCount = Mathf.Max(0, s_ActiveCount - 1);
            s_LastExitFrame = Time.frameCount;
            CurrentPhase = PenaltyPhase.Idle;

            if (m_Ball != null)
            {
                Destroy(m_Ball);
                m_Ball = null;
            }
            if (m_Controller != null) m_Controller.enabled = m_ControllerWasEnabled;
            if (m_HUD != null) m_HUD.ShowGame(false);
        }

        private void UpdateActiveRound()
        {
            switch (CurrentPhase)
            {
                case PenaltyPhase.Aim:
                    m_AimT = PenaltyRules.Cursor(Time.time - m_PhaseStart, PenaltyRules.AimSweepSpeed);
                    m_HUD.SetPhase(PenaltyPhase.Aim, m_AimT, m_PowerT);
                    if (WasActionPressed()) HandleActionInput();
                    break;

                case PenaltyPhase.Power:
                    m_PowerT = PenaltyRules.Cursor(Time.time - m_PhaseStart, PenaltyRules.PowerSweepSpeed);
                    m_HUD.SetPhase(PenaltyPhase.Power, m_AimT, m_PowerT);
                    if (WasActionPressed()) HandleActionInput();
                    break;

                case PenaltyPhase.Flight:
                    if (m_IsBouncing)
                    {
                        m_BounceElapsed += Time.deltaTime;
                        if (m_Ball != null)
                        {
                            m_BounceVel.y += Physics.gravity.y * Time.deltaTime;
                            Vector3 next = m_Ball.transform.position + m_BounceVel * Time.deltaTime;
                            float floorY = (m_GoalCenter != null ? m_GoalCenter.position.y : 0f) + 0.13f;
                            if (next.y < floorY)
                            {
                                next.y = floorY;
                                m_BounceVel.y = Mathf.Abs(m_BounceVel.y) * 0.45f;
                                m_BounceVel.x *= 0.78f;
                                m_BounceVel.z *= 0.78f;
                            }
                            m_Ball.transform.position = next;
                            m_Ball.transform.Rotate(360f * Time.deltaTime, 220f * Time.deltaTime, 0f);
                        }
                        if (m_BounceElapsed >= 0.75f)
                        {
                            m_IsBouncing = false;
                            FinishShot();
                        }
                        break;
                    }

                    m_FlightT += Time.deltaTime / Mathf.Max(0.1f, m_FlightSeconds);
                    if (m_Ball != null)
                    {
                        float t = Mathf.Clamp01(m_FlightT);
                        Vector3 pos = Vector3.Lerp(m_BallStart, m_BallEnd, t);
                        pos.y += Mathf.Sin(t * Mathf.PI) * 0.65f;
                        m_Ball.transform.position = pos;
                    }
                    if (m_FlightT >= 1f)
                    {
                        if (LastOutcome == PenaltyOutcome.Saved)
                        {
                            StartKeeperBounce();
                        }
                        else
                        {
                            FinishShot();
                        }
                    }
                    break;
            }
        }

        private void HandleActionInput()
        {
            if (!IsActive || m_LastActionFrame == Time.frameCount) return;
            m_LastActionFrame = Time.frameCount;

            if (CurrentPhase == PenaltyPhase.Aim)
            {
                CurrentPhase = PenaltyPhase.Power;
                m_PhaseStart = Time.time;
            }
            else if (CurrentPhase == PenaltyPhase.Power)
            {
                KickBall();
            }
        }

        private void BeginAim()
        {
            CurrentPhase = PenaltyPhase.Aim;
            m_PhaseStart = Time.time;
            m_AimT = 0.5f;
            m_PowerT = 0.5f;
            SpawnBallAtSpot();
            m_HUD.SetPhase(PenaltyPhase.Aim, m_AimT, m_PowerT);
        }

        private void KickBall()
        {
            m_KickPoseUntil = Time.time + 0.45f;
            float aimX = PenaltyRules.AimTargetX(m_AimT);
            float keeperX = m_Goalkeeper != null ? m_Goalkeeper.localPosition.x - m_KeeperBaseLocalPos.x : 0f;
            LastOutcome = PenaltyRules.ResolveShot(aimX, m_PowerT, keeperX);

            m_BallStart = m_Ball != null ? m_Ball.transform.position : transform.position + Vector3.up * 0.22f;
            Vector3 right = m_GoalCenter.right;
            float height = LastOutcome == PenaltyOutcome.MissOver ? 2.8f : (0.35f + m_PowerT * 1.4f);
            m_BallEnd = m_GoalCenter.position + right * aimX + Vector3.up * height;
            if (LastOutcome == PenaltyOutcome.Saved && m_Goalkeeper != null)
            {
                m_BallEnd = m_Goalkeeper.position + Vector3.up * 0.6f;
            }

            CurrentPhase = PenaltyPhase.Flight;
            m_FlightT = 0f;
            m_IsBouncing = false;
            m_HUD.SetPhase(PenaltyPhase.Flight, m_AimT, m_PowerT);
        }

        private void StartKeeperBounce()
        {
            m_IsBouncing = true;
            m_BounceElapsed = 0f;
            Vector3 backDir = m_GoalCenter != null ? -m_GoalCenter.forward : -Vector3.forward;
            Vector3 sideDir = m_GoalCenter != null ? m_GoalCenter.right : Vector3.right;
            float sideSign = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            m_BounceVel = backDir * 6.8f + sideDir * (sideSign * 4.2f) + Vector3.up * 3.8f;
            m_HUD.ShowResult("THỦ MÔN ĐỠ BẬT RA!", new Color(1f, 0.58f, 0.14f), 1.4f);
        }

        private void FinishShot()
        {
            bool scored = LastOutcome == PenaltyOutcome.Goal;
            m_Results[ShotIndex - 1] = scored;
            if (scored)
            {
                Goals++;
                m_HUD.ShowResult("VÀO!! +1 BÀN", new Color(0.22f, 0.94f, 0.45f), 1.4f);
            }
            else if (LastOutcome == PenaltyOutcome.Saved)
            {
                m_HUD.ShowResult("THỦ MÔN ĐỠ ĐƯỢC!", new Color(1f, 0.58f, 0.14f), 1.4f);
            }
            else if (LastOutcome == PenaltyOutcome.MissOver)
            {
                m_HUD.ShowResult("VỌT XÀ NGANG!", new Color(0.95f, 0.30f, 0.28f), 1.4f);
            }
            else
            {
                m_HUD.ShowResult("RA NGOÀI!", new Color(0.95f, 0.30f, 0.28f), 1.4f);
            }

            if (ShotIndex >= PenaltyRules.ShotsPerRound)
            {
                CompleteRound();
            }
            else
            {
                ShotIndex++;
                m_HUD.UpdateScoreboard(ShotIndex, Goals, PlayerPrefs.GetInt(BestKey, 0), m_Results);
                BeginAim();
            }
        }

        private void CompleteRound()
        {
            int reward = PenaltyRules.Reward(Goals);
            int best = PlayerPrefs.GetInt(BestKey, 0);
            if (Goals > best)
            {
                best = Goals;
                PlayerPrefs.SetInt(BestKey, best);
                PlayerPrefs.Save();
            }
            if (reward > 0 && IUHGuardianInventory.Instance != null)
            {
                IUHGuardianInventory.Instance.AddGold(reward);
            }
            m_HUD.UpdateScoreboard(ShotIndex, Goals, best, m_Results);
            string msg = Goals >= PenaltyRules.ShotsPerRound
                ? $"TOÀN THẮNG 5/5! +{reward} VÀNG"
                : $"KẾT THÚC: {Goals}/{PenaltyRules.ShotsPerRound} BÀN (+{reward} VÀNG)";
            m_HUD.ShowResult(msg, new Color(1f, 0.84f, 0.25f), 2.2f);
            Exit();
        }

        private void SpawnBallAtSpot()
        {
            if (m_Ball != null) Destroy(m_Ball);
            m_Ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            m_Ball.name = "PenaltyBall";
            m_Ball.transform.localScale = Vector3.one * 0.26f;
            Vector3 anchor = m_PenaltySpot != null ? m_PenaltySpot.position : transform.position;
            m_Ball.transform.position = anchor + (m_GoalCenter.position - anchor).normalized * 0.7f + Vector3.up * 0.14f;
            var col = m_Ball.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mr = m_Ball.GetComponent<MeshRenderer>();
            if (mr != null && m_BallMaterial != null) mr.sharedMaterial = m_BallMaterial;
        }

        private void LateUpdate()
        {
            if (!IsActive || m_RightUpperLeg == null) return;
            if (Time.time < m_KickPoseUntil)
            {
                // Follow-through kick forward with the right leg
                m_RightUpperLeg.localRotation = Quaternion.Euler(-65f, 0f, 0f);
                if (m_RightLowerLeg != null) m_RightLowerLeg.localRotation = Quaternion.Euler(10f, 0f, 0f);
            }
            else if (CurrentPhase == PenaltyPhase.Power)
            {
                // Wind-up leg back ready to kick
                m_RightUpperLeg.localRotation = Quaternion.Euler(38f, 0f, 0f);
                if (m_RightLowerLeg != null) m_RightLowerLeg.localRotation = Quaternion.Euler(45f, 0f, 0f);
            }
        }

        private void CacheLegBones(Transform player)
        {
            var anim = player != null ? player.GetComponentInChildren<Animator>() : null;
            if (anim != null && anim.isHuman)
            {
                m_RightUpperLeg = anim.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                m_RightLowerLeg = anim.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            }
            else
            {
                m_RightUpperLeg = null;
                m_RightLowerLeg = null;
            }
        }

        private bool InSpot(Transform player, float scale = 1f)
        {
            if (player == null) return false;
            Vector3 anchor = m_PenaltySpot != null ? m_PenaltySpot.position : transform.position;
            Vector3 d = player.position - anchor;
            d.y = 0f;
            return d.magnitude <= m_SpotRadius * scale;
        }

        private static bool OtherActivityRunning()
        {
            var match3 = Match3CombatManager.Instance;
            return IUHSkyRaidDirector.AnyRunning
                || IUHBasketballCourt.BlocksExplorationInput
                || IUHFestivalBooth.BlocksExplorationInput
                || IUHFountainFishing.BlocksExplorationInput
                || (match3 != null && match3.BlocksExplorationInput);
        }

        private static bool WasInteractPressed()
        {
            return IUHInputHelper.IsInteractKeyDown();
        }

        private static bool WasActionPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Space);
#endif
        }

        private static bool WasEscapePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
    }
}
