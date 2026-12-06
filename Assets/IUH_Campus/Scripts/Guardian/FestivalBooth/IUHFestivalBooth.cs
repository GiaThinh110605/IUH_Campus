using System.Collections.Generic;
using IUHCampus.Core;
using IUHCampus.Guardian.Basketball;
using IUHCampus.Guardian.Match3;
using IUHCampus.Guardian.SkyRaid;
using StarterAssets;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace IUHCampus.Guardian.FestivalBooth
{
    /// <summary>
    /// Festival Can-Knockdown booth: stand in the throw circle and press [E] to start.
    /// Players lock Aim and Power in up to 5 throws to topple a 6-can pyramid on a moving platform.
    /// Clearing all 6 cans on the first throw awards a Jackpot gold bonus.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IUHFestivalBooth : MonoBehaviour
    {
        private const string BestKey = "IUH_FESTIVAL_BOOTH_BEST";
        private const float CanToppleAngleDeg = 42f;
        private const float CanFallDropThreshold = 0.22f;

        [SerializeField] private Transform m_ThrowSpot;
        [SerializeField] private Transform m_Table;
        [SerializeField] private Transform m_TargetPlatform;
        [SerializeField] private float m_SpotRadius = 2.0f;
        [SerializeField] private float m_MoveAmplitude = 0.95f;
        [SerializeField] private float m_MoveFrequency = 0.35f;
        [SerializeField] private float m_FlightTimeout = 2.0f;
        [SerializeField] private Material m_BallMaterial;
        [SerializeField] private Material m_CanMaterial;

        private static int s_ActiveCount;
        private static int s_LastExitFrame = -1;

        public static bool BlocksExplorationInput => s_ActiveCount > 0 || s_LastExitFrame == Time.frameCount;

        public bool IsActive { get; private set; }
        public BoothPhase CurrentPhase { get; private set; } = BoothPhase.Idle;
        public int ThrowsLeft { get; private set; }
        public int KnockedCans { get; private set; }
        public BoothRoundSummary LastSummary { get; private set; }

        private Transform m_Player;
        private Transform m_RightUpperArm;
        private Transform m_RightLowerArm;
        private float m_ThrowPoseUntil;
        private ThirdPersonController m_Controller;
        private bool m_ControllerWasEnabled;
        private IUHFestivalBoothHUD m_HUD;
        private readonly List<Rigidbody> m_Cans = new List<Rigidbody>(FestivalBoothRules.TotalCans);
        private readonly List<Vector3> m_CanLocalOffsets = new List<Vector3>(FestivalBoothRules.TotalCans);
        private Vector3 m_PlatformBaseLocalPos;
        private GameObject m_ActiveBall;
        private float m_PhaseStart;
        private float m_AimT = 0.5f;
        private float m_PowerT = 0.5f;
        private float m_FlightElapsed;
        private int m_LastActionFrame = -1;

        public void Configure(Transform throwSpot, Transform table, Transform targetPlatform)
        {
            m_ThrowSpot = throwSpot;
            m_Table = table;
            m_TargetPlatform = targetPlatform;
            if (m_TargetPlatform != null) m_PlatformBaseLocalPos = m_TargetPlatform.localPosition;
        }

        private void Awake()
        {
            m_HUD = IUHFestivalBoothHUD.Create();
            m_HUD.OnPromptClicked += HandlePromptClick;
            m_HUD.OnActionClicked += HandleActionInput;
            m_HUD.OnExitClicked += Exit;
            if (m_TargetPlatform != null) m_PlatformBaseLocalPos = m_TargetPlatform.localPosition;
            EnsureCanPyramid();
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
            if (m_ActiveBall != null) Destroy(m_ActiveBall);
        }

        private void Update()
        {
            if (m_TargetPlatform != null)
            {
                float offsetX = FestivalBoothRules.TargetOffsetX(Time.time, m_MoveAmplitude, m_MoveFrequency);
                m_TargetPlatform.localPosition = m_PlatformBaseLocalPos + new Vector3(offsetX, 0f, 0f);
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
            if (IsActive || m_TargetPlatform == null || OtherActivityRunning() || !InSpot(player)) return false;

            m_Player = player;
            IsActive = true;
            s_ActiveCount++;
            ThrowsLeft = FestivalBoothRules.ThrowsPerRound;
            KnockedCans = 0;
            CacheArmBones(player);

            m_Controller = player.GetComponent<ThirdPersonController>();
            if (m_Controller != null)
            {
                m_ControllerWasEnabled = m_Controller.enabled;
                m_Controller.ResetMotion();
                m_Controller.enabled = false;
            }

            Vector3 toTarget = m_TargetPlatform.position - player.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.01f)
            {
                player.rotation = Quaternion.LookRotation(toTarget);
                if (m_Controller != null) m_Controller.SetCameraOrientation(toTarget.normalized + Vector3.down * 0.08f);
            }

            EnsureCanPyramid();
            ResetCanPyramid();
            m_HUD.SetPrompt(false);
            m_HUD.ShowGame(true);
            m_HUD.UpdateScoreboard(0, ThrowsLeft, PlayerPrefs.GetInt(BestKey, 0));
            BeginAim();
            return true;
        }

        public void Exit()
        {
            if (!IsActive) return;
            IsActive = false;
            s_ActiveCount = Mathf.Max(0, s_ActiveCount - 1);
            s_LastExitFrame = Time.frameCount;
            CurrentPhase = BoothPhase.Idle;

            if (m_ActiveBall != null)
            {
                Destroy(m_ActiveBall);
                m_ActiveBall = null;
            }
            if (m_Controller != null)
            {
                m_Controller.enabled = m_ControllerWasEnabled;
            }
            if (m_HUD != null)
            {
                m_HUD.ShowGame(false);
            }
        }

        private void UpdateActiveRound()
        {
            switch (CurrentPhase)
            {
                case BoothPhase.Aim:
                    m_AimT = FestivalBoothRules.Cursor(Time.time - m_PhaseStart, FestivalBoothRules.AimSweepSpeed);
                    m_HUD.SetPhase(BoothPhase.Aim, m_AimT, m_PowerT);
                    if (WasActionPressed()) HandleActionInput();
                    break;

                case BoothPhase.Power:
                    m_PowerT = FestivalBoothRules.Cursor(Time.time - m_PhaseStart, FestivalBoothRules.PowerSweepSpeed);
                    m_HUD.SetPhase(BoothPhase.Power, m_AimT, m_PowerT);
                    if (WasActionPressed()) HandleActionInput();
                    break;

                case BoothPhase.Flight:
                    m_FlightElapsed += Time.deltaTime;
                    int currentKnocked = CountKnockedCans();
                    if (currentKnocked != KnockedCans)
                    {
                        KnockedCans = currentKnocked;
                        m_HUD.UpdateScoreboard(KnockedCans, ThrowsLeft, PlayerPrefs.GetInt(BestKey, 0));
                    }
                    if (m_FlightElapsed >= m_FlightTimeout || KnockedCans >= FestivalBoothRules.TotalCans)
                    {
                        FinishThrow();
                    }
                    break;

                case BoothPhase.RoundEnd:
                    if (Time.time - m_PhaseStart >= 2.2f)
                    {
                        Exit();
                    }
                    break;
            }
        }

        private void HandleActionInput()
        {
            if (!IsActive || m_LastActionFrame == Time.frameCount) return;
            m_LastActionFrame = Time.frameCount;

            if (CurrentPhase == BoothPhase.Aim)
            {
                CurrentPhase = BoothPhase.Power;
                m_PhaseStart = Time.time;
            }
            else if (CurrentPhase == BoothPhase.Power)
            {
                LaunchBall();
            }
        }

        private void BeginAim()
        {
            CurrentPhase = BoothPhase.Aim;
            m_PhaseStart = Time.time;
            m_AimT = 0.5f;
            m_PowerT = 0.5f;
            m_HUD.SetPhase(BoothPhase.Aim, m_AimT, m_PowerT);
        }

        private void LaunchBall()
        {
            ThrowsLeft = Mathf.Max(0, ThrowsLeft - 1);
            m_ThrowPoseUntil = Time.time + 0.45f;
            CurrentPhase = BoothPhase.Flight;
            m_FlightElapsed = 0f;
            m_HUD.SetPhase(BoothPhase.Flight, m_AimT, m_PowerT);
            m_HUD.UpdateScoreboard(KnockedCans, ThrowsLeft, PlayerPrefs.GetInt(BestKey, 0));

            if (m_ActiveBall != null) Destroy(m_ActiveBall);
            m_ActiveBall = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            m_ActiveBall.name = "BoothBall";
            m_ActiveBall.transform.localScale = Vector3.one * 0.24f;

            Vector3 origin = m_Player != null
                ? m_Player.position + Vector3.up * 1.35f + m_Player.forward * 0.45f
                : transform.position + Vector3.up * 1.35f;
            m_ActiveBall.transform.position = origin;

            var mr = m_ActiveBall.GetComponent<MeshRenderer>();
            if (mr != null && m_BallMaterial != null) mr.sharedMaterial = m_BallMaterial;

            var rb = m_ActiveBall.AddComponent<Rigidbody>();
            rb.mass = 0.85f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            Vector3 baseDir = (m_TargetPlatform.position + Vector3.up * 0.35f - origin).normalized;
            float angleDeg = FestivalBoothRules.AimAngleDegrees(m_AimT);
            Vector3 launchDir = Quaternion.Euler(-10f, angleDeg, 0f) * baseDir;
            rb.linearVelocity = launchDir * FestivalBoothRules.ThrowSpeed(m_PowerT);
        }

        private void FinishThrow()
        {
            KnockedCans = CountKnockedCans();
            if (m_ActiveBall != null)
            {
                Destroy(m_ActiveBall);
                m_ActiveBall = null;
            }

            if (KnockedCans >= FestivalBoothRules.TotalCans || ThrowsLeft <= 0)
            {
                CompleteRound();
            }
            else
            {
                m_HUD.UpdateScoreboard(KnockedCans, ThrowsLeft, PlayerPrefs.GetInt(BestKey, 0));
                BeginAim();
            }
        }

        private void CompleteRound()
        {
            int throwsUsed = FestivalBoothRules.ThrowsPerRound - ThrowsLeft;
            LastSummary = FestivalBoothRules.EvaluateRound(KnockedCans, throwsUsed);

            int best = PlayerPrefs.GetInt(BestKey, 0);
            if (LastSummary.KnockedCans > best)
            {
                best = LastSummary.KnockedCans;
                PlayerPrefs.SetInt(BestKey, best);
                PlayerPrefs.Save();
            }

            if (LastSummary.GoldReward > 0 && IUHGuardianInventory.Instance != null)
            {
                IUHGuardianInventory.Instance.AddGold(LastSummary.GoldReward);
            }

            m_HUD.UpdateScoreboard(KnockedCans, ThrowsLeft, best);

            if (LastSummary.IsJackpot)
            {
                m_HUD.ShowResult($"JACKPOT! 1 PHÁT ĐỔ SẠCH!\n+{LastSummary.GoldReward} VÀNG", new Color(1f, 0.84f, 0.2f), 2.2f);
            }
            else if (LastSummary.IsCleared)
            {
                m_HUD.ShowResult($"ĐỔ SẠCH {LastSummary.KnockedCans} LON!\n+{LastSummary.GoldReward} VÀNG", new Color(0.25f, 0.92f, 0.42f), 2.2f);
            }
            else
            {
                m_HUD.ShowResult($"ĐỔ {LastSummary.KnockedCans}/{FestivalBoothRules.TotalCans} LON\n+{LastSummary.GoldReward} VÀNG", Color.white, 2.2f);
            }

            CurrentPhase = BoothPhase.RoundEnd;
            m_PhaseStart = Time.time;
            m_HUD.SetPhase(BoothPhase.RoundEnd, m_AimT, m_PowerT);
        }

        private int CountKnockedCans()
        {
            if (m_TargetPlatform == null) return 0;
            float tableY = m_TargetPlatform.position.y;
            int knocked = 0;
            for (int i = 0; i < m_Cans.Count; i++)
            {
                var rb = m_Cans[i];
                if (rb == null) continue;
                float tilt = Vector3.Angle(rb.transform.up, Vector3.up);
                bool fallen = rb.transform.position.y < tableY - CanFallDropThreshold;
                if (tilt >= CanToppleAngleDeg || fallen) knocked++;
            }
            return knocked;
        }

        private void EnsureCanPyramid()
        {
            if (m_Cans.Count == FestivalBoothRules.TotalCans || m_TargetPlatform == null) return;

            m_Cans.Clear();
            m_CanLocalOffsets.Clear();

            var existingRbs = m_TargetPlatform.GetComponentsInChildren<Rigidbody>(true);
            for (int i = 0; i < existingRbs.Length; i++)
            {
                if (existingRbs[i].gameObject.name.StartsWith("Can_"))
                {
                    m_Cans.Add(existingRbs[i]);
                    m_CanLocalOffsets.Add(existingRbs[i].transform.localPosition);
                }
            }

            if (m_Cans.Count == FestivalBoothRules.TotalCans) return;

            // Fallback: spawn 3-2-1 pyramid at runtime if builder wasn't used (e.g. PlayMode tests)
            m_Cans.Clear();
            m_CanLocalOffsets.Clear();
            Vector3[] offsets =
            {
                new Vector3(-0.24f, 0.16f, 0f),
                new Vector3(0f, 0.16f, 0f),
                new Vector3(0.24f, 0.16f, 0f),
                new Vector3(-0.12f, 0.42f, 0f),
                new Vector3(0.12f, 0.42f, 0f),
                new Vector3(0f, 0.68f, 0f)
            };

            for (int i = 0; i < offsets.Length; i++)
            {
                var can = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                can.name = $"Can_{i + 1}";
                can.transform.SetParent(m_TargetPlatform, false);
                can.transform.localPosition = offsets[i];
                can.transform.localScale = new Vector3(0.16f, 0.12f, 0.16f);
                var mr = can.GetComponent<MeshRenderer>();
                if (mr != null && m_CanMaterial != null) mr.sharedMaterial = m_CanMaterial;
                var rb = can.AddComponent<Rigidbody>();
                rb.mass = 0.25f;
                m_Cans.Add(rb);
                m_CanLocalOffsets.Add(offsets[i]);
            }
        }

        private void ResetCanPyramid()
        {
            for (int i = 0; i < m_Cans.Count; i++)
            {
                var rb = m_Cans[i];
                if (rb == null) continue;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.transform.localPosition = m_CanLocalOffsets[i];
                rb.transform.localRotation = Quaternion.identity;
            }
        }

        private void LateUpdate()
        {
            if (!IsActive || m_RightUpperArm == null) return;
            if (Time.time < m_ThrowPoseUntil)
            {
                m_RightUpperArm.localRotation = Quaternion.Euler(-75f, 0f, 12f);
                if (m_RightLowerArm != null) m_RightLowerArm.localRotation = Quaternion.Euler(-20f, 0f, 0f);
            }
            else if (CurrentPhase == BoothPhase.Aim || CurrentPhase == BoothPhase.Power)
            {
                m_RightUpperArm.localRotation = Quaternion.Euler(-125f, 0f, 18f);
                if (m_RightLowerArm != null) m_RightLowerArm.localRotation = Quaternion.Euler(-65f, 0f, 0f);
            }
        }

        private void CacheArmBones(Transform player)
        {
            var anim = player != null ? player.GetComponentInChildren<Animator>() : null;
            if (anim != null && anim.isHuman)
            {
                m_RightUpperArm = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
                m_RightLowerArm = anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
            }
            else
            {
                m_RightUpperArm = null;
                m_RightLowerArm = null;
            }
        }

        private bool InSpot(Transform player, float scale = 1f)
        {
            if (player == null || m_ThrowSpot == null) return false;
            Vector3 d = player.position - m_ThrowSpot.position;
            d.y = 0f;
            return d.magnitude <= m_SpotRadius * scale;
        }

        private static bool OtherActivityRunning()
        {
            var match3 = Match3CombatManager.Instance;
            return IUHSkyRaidDirector.AnyRunning
                || IUHBasketballCourt.BlocksExplorationInput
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
