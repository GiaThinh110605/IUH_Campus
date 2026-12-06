using System.Collections.Generic;
using IUHCampus.Core;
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
        Animator m_Animator;
        Transform m_RightUpperArm, m_RightLowerArm, m_RightHand;
        Transform m_LeftUpperArm, m_LeftLowerArm, m_LeftHand;
        float m_BasePlayerY, m_PoseBlend, m_NetPulseT;
        Texture2D m_BallTex;
        Material m_RuntimeBallMat;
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

        float CurrentCursor => BasketballRules.Cursor((Time.time - m_PhaseStart) * (Application.isMobilePlatform ? 0.70f : 1f), BasketballRules.CursorSpeed(Made));

        void Awake()
        {
            m_HUD = IUHBasketballHUD.Create();
            m_HUD.OnExitClicked += Exit;
            m_HUD.OnPromptClicked += HandlePromptClicked;
        }

        void HandlePromptClicked()
        {
            var player = FindPlayer();
            if (player != null) TryStart(player);
        }

        void OnDestroy()
        {
            if (IsActive) Exit();
            if (m_HUD != null) Destroy(m_HUD.gameObject);
            if (m_Ball != null) Destroy(m_Ball);
            if (m_RuntimeBallMat != null) Destroy(m_RuntimeBallMat);
            if (m_BallTex != null) Destroy(m_BallTex);
        }

        bool InSpot(Transform player, float scale = 1f)
        {
            if (player == null || m_ThrowSpot == null) return false;
            Vector3 d = player.position - m_ThrowSpot.position;
            d.y = 0f;
            return d.magnitude <= m_SpotRadius * scale;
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
            m_BasePlayerY = player.position.y;
            m_PoseBlend = 0f;
            CacheHumanoidBones(player);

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
            m_PoseBlend = 0f;
            RestorePlayerHeight();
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
                if (canStart && (Pressed(KeyCode.E) || IUHInputHelper.IsInteractKeyDown())) TryStart(player);
                return;
            }

            if (IUHSkyRaidDirector.AnyRunning || Pressed(KeyCode.Escape) || (m_Player != null && !InSpot(m_Player, 2.2f))) { Exit(); return; }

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

        // ---- Procedural throw animation (Humanoid VRoid-safe world-space arm aim) ----------------------------

        void CacheHumanoidBones(Transform player)
        {
            m_Animator = player != null ? player.GetComponentInChildren<Animator>() : null;
            if (m_Animator != null && m_Animator.isHuman)
            {
                m_RightUpperArm = m_Animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                m_RightLowerArm = m_Animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
                m_RightHand     = m_Animator.GetBoneTransform(HumanBodyBones.RightHand);
                m_LeftUpperArm  = m_Animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                m_LeftLowerArm  = m_Animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                m_LeftHand      = m_Animator.GetBoneTransform(HumanBodyBones.LeftHand);
            }
            else
            {
                m_RightUpperArm = m_RightLowerArm = m_RightHand = null;
                m_LeftUpperArm = m_LeftLowerArm = m_LeftHand = null;
            }
        }

        void RestorePlayerHeight()
        {
            if (m_Player == null) return;
            Vector3 p = m_Player.position;
            p.y = m_BasePlayerY;
            m_Player.position = p;
        }

        void LateUpdate()
        {
            // Subtle hoop net bounce when a shot scores
            if (m_NetPulseT > 0f && m_Rim != null)
            {
                m_NetPulseT = Mathf.Max(0f, m_NetPulseT - Time.deltaTime * 2.5f);
                Transform net = m_Rim.Find("Net");
                if (net != null)
                {
                    float s = 1f + Mathf.Sin(m_NetPulseT * Mathf.PI * 3f) * .12f * m_NetPulseT;
                    net.localScale = new Vector3(s, 1f / s, s);
                }
            }

            if (!IsActive || m_Player == null) return;

            // Smooth jump-shot vertical arc during the first 45% of ball flight
            float jumpY = 0f;
            if (CurrentPhase == Phase.Flight)
            {
                float jt = Mathf.Clamp01(m_FlightT / .45f);
                jumpY = Mathf.Sin(jt * Mathf.PI) * .20f;
            }
            else
            {
                // Subtle breathing bob while aiming
                jumpY = Mathf.Sin(Time.time * 2.8f) * .012f;
            }
            Vector3 pos = m_Player.position;
            pos.y = m_BasePlayerY + jumpY;
            m_Player.position = pos;

            // Smooth blend in when entering the throw stance, ease out at end of follow-through
            float targetBlend = (CurrentPhase == Phase.Flight && m_FlightT > .72f) ? 0f : 1f;
            m_PoseBlend = Mathf.MoveTowards(m_PoseBlend, targetBlend, Time.deltaTime * 6.5f);

            bool hasArms = m_RightUpperArm != null && m_RightLowerArm != null && m_RightHand != null
                        && m_LeftUpperArm != null && m_LeftLowerArm != null && m_LeftHand != null;

            if (hasArms && m_PoseBlend > .001f)
            {
                Vector3 fwd = m_Player.forward;
                Vector3 right = m_Player.right;
                Vector3 up = Vector3.up;

                // Release progress: 0 = holding ball above forehead, 1 = full follow-through toward hoop
                float release = CurrentPhase == Phase.Flight ? Smoothstep(0f, .24f, m_FlightT) : 0f;

                Vector3 rUpperAim = (fwd * .70f + up * .64f + right * .16f).normalized;
                Vector3 rLowerAim = (fwd * .32f + up * .90f - right * .28f).normalized;
                Vector3 lUpperAim = (fwd * .70f + up * .64f - right * .16f).normalized;
                Vector3 lLowerAim = (fwd * .32f + up * .90f + right * .28f).normalized;

                Vector3 rUpperShoot = (fwd * .48f + up * .88f + right * .05f).normalized;
                Vector3 rLowerShoot = (fwd * .62f + up * .78f).normalized;
                Vector3 lUpperShoot = (fwd * .52f + up * .83f - right * .12f).normalized;
                Vector3 lLowerShoot = (fwd * .46f + up * .87f + right * .08f).normalized;

                AimBone(m_RightUpperArm, m_RightLowerArm, Vector3.Slerp(rUpperAim, rUpperShoot, release), m_PoseBlend);
                AimBone(m_RightLowerArm, m_RightHand,     Vector3.Slerp(rLowerAim, rLowerShoot, release), m_PoseBlend);
                AimBone(m_LeftUpperArm,  m_LeftLowerArm,  Vector3.Slerp(lUpperAim, lUpperShoot, release), m_PoseBlend);
                AimBone(m_LeftLowerArm,  m_LeftHand,      Vector3.Slerp(lLowerAim, lLowerShoot, release), m_PoseBlend);
            }

            // Keep ball cradled between both hands while aiming
            if (CurrentPhase != Phase.Flight && m_Ball != null && m_Ball.activeSelf)
            {
                m_Ball.transform.position = HandPosition();
            }
        }

        static void AimBone(Transform bone, Transform child, Vector3 desiredWorldDir, float weight)
        {
            Vector3 currentDir = child.position - bone.position;
            if (currentDir.sqrMagnitude < .00001f) return;
            Quaternion delta = Quaternion.FromToRotation(currentDir.normalized, desiredWorldDir.normalized);
            bone.rotation = Quaternion.Slerp(bone.rotation, delta * bone.rotation, weight);
        }

        static float Smoothstep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / Mathf.Max(.0001f, b - a));
            return t * t * (3f - 2f * t);
        }

        // ---- Ball flight -------------------------------------------------------------------------------------

        Vector3 HandPosition()
        {
            if (m_RightHand != null && m_LeftHand != null && m_Player != null)
                return (m_RightHand.position + m_LeftHand.position) * .5f + m_Player.forward * .09f + Vector3.up * .07f;

            Transform from = m_Player != null ? m_Player : m_ThrowSpot;
            // Fallback when player has no Humanoid Animator (e.g., headless PlayMode tests).
            return from.position + Vector3.up * 2.05f + from.forward * .2f;
        }

        GameObject CreateBall()
        {
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Basketball";
            Destroy(ball.GetComponent<Collider>());
            ball.transform.localScale = Vector3.one * .24f;
            var r = ball.GetComponent<Renderer>();
            if (m_BallTex == null) m_BallTex = CreateBasketballTexture(256, 128);
            if (m_RuntimeBallMat == null)
            {
                m_RuntimeBallMat = m_BallMaterial != null ? new Material(m_BallMaterial) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m_RuntimeBallMat.SetColor("_BaseColor", Color.white);
                m_RuntimeBallMat.SetTexture("_BaseMap", m_BallTex);
                m_RuntimeBallMat.SetFloat("_Smoothness", .32f);
            }
            r.sharedMaterial = m_RuntimeBallMat;
            return ball;
        }

        static Texture2D CreateBasketballTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[w * h];
            Color leather = new Color(.92f, .40f, .10f, 1f);
            Color leatherDark = new Color(.78f, .31f, .07f, 1f);
            Color seamCol = new Color(.09f, .07f, .06f, 1f);

            for (int y = 0; y < h; y++)
            {
                float v = (y + .5f) / h;           // 0..1 (south pole to north pole)
                float lat = (v - .5f) * Mathf.PI;  // -pi/2..pi/2
                float cy = Mathf.Sin(lat);
                float cr = Mathf.Cos(lat);
                for (int x = 0; x < w; x++)
                {
                    float u = (x + .5f) / w;
                    float lon = u * Mathf.PI * 2f;
                    float px = cr * Mathf.Cos(lon);
                    float pz = cr * Mathf.Sin(lon);

                    // Equator seam, meridian seam, and two curved side rib seams
                    bool seam = Mathf.Abs(cy) < .042f
                        || Mathf.Abs(px) < .042f
                        || Mathf.Abs(Mathf.Abs(pz) - .55f * Mathf.Cos(lat * .85f)) < .036f;

                    // Subtle pebble grain
                    float grain = (((x * 37 + y * 91) & 15) / 15f) * .12f;
                    Color c = seam ? seamCol : Color.Lerp(leatherDark, leather, .7f + grain);
                    pixels[y * w + x] = c;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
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
                m_NetPulseT = 1f;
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
            if (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
                return false;
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                int id = Touchscreen.current.primaryTouch.touchId.ReadValue();
                if (UnityEngine.EventSystems.EventSystem.current != null &&
                    UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject(id))
                    return false;
                return true;
            }
#endif
            try { return Input.GetMouseButtonDown(0); } catch { return false; }
        }
    }
}
