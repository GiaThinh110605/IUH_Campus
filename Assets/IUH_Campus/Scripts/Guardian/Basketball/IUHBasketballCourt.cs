using System.Collections.Generic;
using IUHCampus.Guardian.Match3;
using IUHCampus.Guardian.SkyRaid;
using StarterAssets;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace IUHCampus.Guardian.Basketball
{
    /// <summary>
    /// One-hoop basketball minigame. Stand in the throw circle, [E] to start; each of the 5 balls locks the
    /// HƯỚNG bar then the LỰC bar (Space / click). The ball flies a precomputed arc that always matches the
    /// colours: green + green scores, orange bounces off the rim, red misses. [Esc] leaves at any time.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IUHBasketballCourt : MonoBehaviour
    {
        public enum Phase { Idle, Direction, Power, Flight }

        const string BestKey = "IUH_BASKETBALL_BEST";

        [SerializeField] Transform m_ThrowSpot;
        [SerializeField] Transform m_Rim;
        [SerializeField] float m_SpotRadius = 1.2f;
        [SerializeField] Material m_BallMaterial;

        static int s_ActiveCount, s_LastExitFrame = -1;

        /// <summary>Playing, or left on this very frame (the [Esc] that closed it must not also free the cursor).</summary>
        public static bool BlocksExplorationInput => s_ActiveCount > 0 || s_LastExitFrame == Time.frameCount;

        public bool IsActive { get; private set; }
        public Phase CurrentPhase { get; private set; }
        public int Ball { get; private set; }
        public int Made { get; private set; }
        public ShotOutcome LastOutcome { get; private set; }
        public float FlightSeconds { get; set; } = .9f;

        Transform m_Player;
        ThirdPersonController m_Controller;
        bool m_ControllerWasEnabled;
        IUHBasketballHUD m_HUD;
        readonly bool?[] m_Results = new bool?[BasketballRules.BallsPerRound];
        float m_PhaseStart, m_DirectionT, m_FlightT;
        int m_LastLockFrame = -1, m_ReapplyFrame = -1;
        GameObject m_Ball;
        readonly List<Vector3[]> m_Path = new List<Vector3[]>();

        public void Configure(Transform throwSpot, Transform rim)
        {
            m_ThrowSpot = throwSpot;
            m_Rim = rim;
        }

        float CurrentCursor => BasketballRules.Cursor(Time.time - m_PhaseStart, BasketballRules.CursorSpeed(Made));

        void Awake() => m_HUD = IUHBasketballHUD.Create();

        void OnDestroy()
        {
            if (IsActive) Exit();
            if (m_HUD != null) Destroy(m_HUD.gameObject);
            if (m_Ball != null) Destroy(m_Ball);
        }

        bool InSpot(Transform player)
        {
            if (player == null || m_ThrowSpot == null) return false;
            Vector3 d = player.position - m_ThrowSpot.position;
            d.y = 0f;
            return d.magnitude <= m_SpotRadius;
        }

        static bool OtherActivityRunning()
        {
            var match3 = Match3CombatManager.Instance;
            return IUHSkyRaidDirector.AnyRunning || (match3 != null && match3.BlocksExplorationInput);
        }

        public bool TryStart(Transform player)
        {
            if (IsActive || m_Rim == null || OtherActivityRunning() || !InSpot(player)) return false;
            m_Player = player;
            IsActive = true;
            s_ActiveCount++;
            Ball = 1;
            Made = 0;
            for (int i = 0; i < m_Results.Length; i++) m_Results[i] = null;

            m_Controller = player.GetComponent<ThirdPersonController>();
            if (m_Controller != null)
            {
                m_ControllerWasEnabled = m_Controller.enabled;
                m_Controller.ResetMotion();
                m_Controller.enabled = false;
            }
            Vector3 toRim = m_Rim.position - player.position;
            toRim.y = 0f;
            if (toRim.sqrMagnitude > .01f)
            {
                player.rotation = Quaternion.LookRotation(toRim);
                if (m_Controller != null) m_Controller.SetCameraOrientation(toRim.normalized + Vector3.down * .12f);
            }
            m_HUD.SetPrompt(false);
            m_HUD.ShowGame(true);
            BeginBall();
            return true;
        }

        void BeginBall()
        {
            CurrentPhase = Phase.Direction;
            m_PhaseStart = Time.time;
            if (m_Ball == null) m_Ball = CreateBall();
            m_Ball.SetActive(true);
            m_Ball.transform.position = HandPosition();
            RefreshHUD();
        }

        /// <summary>Locks the current bar at its cursor (Space / click).</summary>
        public void Lock() => LockAt(CurrentCursor);

        /// <summary>Locks the current bar at t (0..1). One lock per frame, so one key press cannot lock both bars.</summary>
        public void LockAt(float t)
        {
            if (!IsActive || m_LastLockFrame == Time.frameCount) return;
            if (CurrentPhase == Phase.Direction)
            {
                m_LastLockFrame = Time.frameCount;
                m_DirectionT = t;
                CurrentPhase = Phase.Power;
                m_PhaseStart = Time.time;
            }
            else if (CurrentPhase == Phase.Power)
            {
                m_LastLockFrame = Time.frameCount;
                LastOutcome = BasketballRules.Resolve(m_DirectionT, t, Made);
                BuildPath(LastOutcome);
                CurrentPhase = Phase.Flight;
                m_FlightT = 0f;
            }
            RefreshHUD();
        }

        public void Exit()
        {
            if (!IsActive) return;
            IsActive = false;
            s_ActiveCount = Mathf.Max(0, s_ActiveCount - 1);
            s_LastExitFrame = Time.frameCount;
            m_ReapplyFrame = Time.frameCount + 1;
            CurrentPhase = Phase.Idle;
            if (m_Controller != null) m_Controller.enabled = m_ControllerWasEnabled;
            if (m_Ball != null) m_Ball.SetActive(false);
            m_HUD.ShowGame(false);
        }

        void Update()
        {
            if (m_ReapplyFrame >= 0 && Time.frameCount >= m_ReapplyFrame)
            {
                // Re-lock the cursor / camera the way the exploration controller normally does.
                m_ReapplyFrame = -1;
                var preview = m_Player != null ? m_Player.GetComponent<global::IUHCampus.World.IUHConceptPreviewController>() : null;
                if (preview != null) preview.Apply();
            }

            if (!IsActive)
            {
                var player = FindPlayer();
                bool canStart = InSpot(player) && !OtherActivityRunning();
                m_HUD.SetPrompt(canStart);
                if (canStart && Pressed(KeyCode.E)) TryStart(player);
                return;
            }

            if (IUHSkyRaidDirector.AnyRunning || Pressed(KeyCode.Escape)) { Exit(); return; }

            if (CurrentPhase == Phase.Flight) { Fly(); return; }
            if (Pressed(KeyCode.Space) || ClickPressed()) Lock();
            RefreshHUD();
        }

        Transform FindPlayer()
        {
            if (m_Player == null)
            {
                var student = GameObject.Find("Campus Student");
                if (student != null) m_Player = student.transform;
            }
            return m_Player;
        }

        void RefreshHUD()
        {
            if (!IsActive) return;
            float green = BasketballRules.GreenWidth(Made), cursor = CurrentCursor;
            m_HUD.SetStatus(Ball, m_Results, PlayerPrefs.GetInt(BestKey, 0));
            m_HUD.SetDirection(CurrentPhase == Phase.Direction ? cursor : m_DirectionT, green, CurrentPhase == Phase.Direction);
            m_HUD.SetPower(CurrentPhase == Phase.Power ? cursor : .5f, green, CurrentPhase == Phase.Power);
        }

        // ---- Ball flight -------------------------------------------------------------------------------------

        Vector3 HandPosition()
        {
            Transform from = m_Player != null ? m_Player : m_ThrowSpot;
            // Held over the head (set shot): the camera behind the player would not see it in front of the chest.
            return from.position + Vector3.up * 2.05f + from.forward * .2f;
        }

        GameObject CreateBall()
        {
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Basketball";
            Destroy(ball.GetComponent<Collider>());
            ball.transform.localScale = Vector3.one * .24f;
            var r = ball.GetComponent<Renderer>();
            if (m_BallMaterial != null) r.sharedMaterial = m_BallMaterial;
            else r.material.color = new Color(.93f, .42f, .1f);
            return ball;
        }

        void BuildPath(ShotOutcome outcome)
        {
            m_Path.Clear();
            Vector3 start = m_Ball.transform.position, rim = m_Rim.position;
            Vector3 f = rim - start; f.y = 0f; f.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, f);
            float top = Mathf.Max(start.y, rim.y) + 1.2f;
            Vector3 Ground(Vector3 p) => new Vector3(p.x, m_ThrowSpot.position.y + .12f, p.z);
            switch (outcome)
            {
                case ShotOutcome.Score:
                    Arc(start, rim + Vector3.up * .05f, top);
                    Arc(rim + Vector3.up * .05f, Ground(rim + f * .1f), rim.y);
                    break;
                case ShotOutcome.RimOut:
                    Arc(start, rim - f * .22f, top);
                    Arc(rim - f * .22f, Ground(rim - f * 1.3f + right * .7f), rim.y + .5f);
                    break;
                case ShotOutcome.MissLeft:
                case ShotOutcome.MissRight:
                    Vector3 side = right * (outcome == ShotOutcome.MissLeft ? -1.7f : 1.7f);
                    Arc(start, Ground(rim + side + f * .6f), top);
                    break;
                case ShotOutcome.MissShort:
                    Arc(start, Ground(rim - f * 1.7f), rim.y + .3f);
                    break;
                default: // MissLong: hits the backboard and bounces back
                    Vector3 board = rim + f * .4f + Vector3.up * .55f;
                    Arc(start, board, top + .2f);
                    Arc(board, Ground(rim - f * 2.6f), board.y + .2f);
                    break;
            }
        }

        void Arc(Vector3 from, Vector3 to, float apexY)
        {
            Vector3 mid = (from + to) * .5f;
            mid.y = 2f * Mathf.Max(apexY, Mathf.Max(from.y, to.y)) - (from.y + to.y) * .5f;
            m_Path.Add(new[] { from, mid, to });
        }

        void Fly()
        {
            m_FlightT += Time.deltaTime / Mathf.Max(.01f, FlightSeconds);
            float t = Mathf.Clamp01(m_FlightT) * m_Path.Count;
            int i = Mathf.Min(m_Path.Count - 1, (int)t);
            float u = t - i;
            var seg = m_Path[i];
            m_Ball.transform.position = (1 - u) * (1 - u) * seg[0] + 2 * (1 - u) * u * seg[1] + u * u * seg[2];
            m_Ball.transform.Rotate(Vector3.right, 720f * Time.deltaTime, Space.Self);
            if (m_FlightT < 1f) return;
            FinishShot();
        }

        void FinishShot()
        {
            bool scored = LastOutcome == ShotOutcome.Score;
            m_Results[Ball - 1] = scored;
            if (scored)
            {
                Made++;
                IUHCombatAudio.PlayCoin();
                m_HUD.ShowResult("VÀO RỔ!", new Color(.4f, 1f, .45f), .9f);
            }
            else
            {
                m_HUD.ShowResult(LastOutcome == ShotOutcome.RimOut ? "Chạm vành!" : "Trượt!", LastOutcome == ShotOutcome.RimOut ? new Color(1f, .7f, .2f) : new Color(1f, .35f, .3f), .9f);
            }

            if (Ball >= BasketballRules.BallsPerRound) { FinishRound(); return; }
            Ball++;
            BeginBall();
        }

        void FinishRound()
        {
            int reward = BasketballRules.Reward(Made);
            if (reward > 0 && IUHGuardianInventory.Instance != null) IUHGuardianInventory.Instance.AddGold(reward);
            int best = PlayerPrefs.GetInt(BestKey, 0);
            bool record = Made > best;
            if (record) { PlayerPrefs.SetInt(BestKey, Made); PlayerPrefs.Save(); }
            Vector3 at = (m_Player != null ? m_Player.position : transform.position) + Vector3.up * 2.3f;
            IUHCombatFloatingText.Spawn(at, $"🏀 {Made}/{BasketballRules.BallsPerRound} quả vào" + (reward > 0 ? $"  +{reward} Vàng" : "") + (record ? "\nKỶ LỤC MỚI!" : ""),
                new Color(1f, .85f, .25f), 1.3f);
            Exit();
        }

        // ---- Input -------------------------------------------------------------------------------------------

        static bool Pressed(KeyCode key)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (key == KeyCode.E && kb.eKey.wasPressedThisFrame) return true;
                if (key == KeyCode.Space && kb.spaceKey.wasPressedThisFrame) return true;
                if (key == KeyCode.Escape && kb.escapeKey.wasPressedThisFrame) return true;
            }
#endif
            try { return Input.GetKeyDown(key); } catch { return false; }
        }

        static bool ClickPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
#endif
            try { return Input.GetMouseButtonDown(0); } catch { return false; }
        }
    }
}
