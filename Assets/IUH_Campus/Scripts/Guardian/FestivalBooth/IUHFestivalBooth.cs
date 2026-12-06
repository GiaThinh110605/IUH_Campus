using System;
using System.Collections.Generic;
using IUHCampus.Core;
using IUHCampus.Guardian.Basketball;
using IUHCampus.Guardian.FountainFishing;
using IUHCampus.Guardian.Match3;
using IUHCampus.Guardian.PenaltyKick;
using IUHCampus.Guardian.SkyRaid;
using StarterAssets;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace IUHCampus.Guardian.FestivalBooth
{
    /// <summary>
    /// Festival Claw Machine booth: move the claw in X/Z inside the glass cabinet using WASD or
    /// the on-screen D-pad, then press [Space] / Grab to lower, grip a plushie, and deliver it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IUHFestivalBooth : MonoBehaviour
    {
        private const string CollectionKey = "IUH_CLAW_COLLECTION";
        private const float ClawTopY = 2.15f;
        private const float ClawGrabY = 1.18f;

        private sealed class PlushieSlot
        {
            public GameObject Go;
            public PlushieDef Def;
            public Vector3 BaseLocalPos;
            public bool Grabbed;
        }

        [SerializeField] private Transform m_ThrowSpot;
        [SerializeField] private Transform m_CabinetInterior;
        [SerializeField] private Transform m_ClawHead;
        [SerializeField] private float m_SpotRadius = 2.0f;
        [SerializeField] private GameObject[] m_PlushiePrefabs;

        private static int s_ActiveCount;
        private static int s_LastExitFrame = -1;

        public static bool BlocksExplorationInput => s_ActiveCount > 0 || s_LastExitFrame == Time.frameCount;

        public bool IsActive { get; private set; }
        public BoothPhase CurrentPhase { get; private set; } = BoothPhase.Idle;
        public int PlaysLeft { get; private set; }
        public int GrabbedCount { get; private set; }

        private Transform m_Player;
        private ThirdPersonController m_Controller;
        private bool m_ControllerWasEnabled;
        private IUHFestivalBoothHUD m_HUD;
        private readonly List<PlushieSlot> m_Plushies = new List<PlushieSlot>();
        private HashSet<string> m_Collection;
        private Vector2 m_ClawXZ;
        private float m_ClawY = ClawTopY;
        private PlushieSlot m_HeldPlushie;
        private int m_LastActionFrame = -1;
        private Camera m_ClawCamera;
        private readonly List<Material> m_RuntimeMats = new List<Material>();

        public void Configure(Transform playSpot, Transform cabinetInterior, Transform clawHead)
        {
            m_ThrowSpot = playSpot;
            m_CabinetInterior = cabinetInterior;
            m_ClawHead = clawHead;
        }

        private void Awake()
        {
            m_Collection = DeserializeSet(PlayerPrefs.GetString(CollectionKey, string.Empty));
            m_HUD = IUHFestivalBoothHUD.Create();
            m_HUD.OnPromptClicked += HandlePromptClick;
            m_HUD.OnGrabClicked += HandleGrabInput;
            m_HUD.OnExitClicked += Exit;
            EnsurePlushies();
        }

        private void OnDestroy()
        {
            if (IsActive) Exit();
            if (m_HUD != null)
            {
                m_HUD.OnPromptClicked -= HandlePromptClick;
                m_HUD.OnGrabClicked -= HandleGrabInput;
                m_HUD.OnExitClicked -= Exit;
                Destroy(m_HUD.gameObject);
            }
            DestroyClawCamera();
            for (int i = 0; i < m_RuntimeMats.Count; i++)
            {
                if (m_RuntimeMats[i] != null) Destroy(m_RuntimeMats[i]);
            }
            m_RuntimeMats.Clear();
        }

        private void Update()
        {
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

            UpdateActiveClaw();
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
            if (show && IUHInputHelper.IsInteractKeyDown())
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
            if (IsActive || m_ClawHead == null || OtherActivityRunning() || !InSpot(player)) return false;

            m_Player = player;
            IsActive = true;
            s_ActiveCount++;
            PlaysLeft = FestivalBoothRules.PlaysPerRound;
            GrabbedCount = 0;

            m_Controller = player.GetComponent<ThirdPersonController>();
            Vector3 toMachine = (m_CabinetInterior != null ? m_CabinetInterior.position : m_ClawHead.position) - player.position;
            toMachine.y = 0f;
            if (toMachine.sqrMagnitude > 0.01f)
            {
                player.rotation = Quaternion.LookRotation(toMachine);
                if (m_Controller != null) m_Controller.SetCameraOrientation(toMachine.normalized + Vector3.down * 0.12f);
            }
            if (m_Controller != null)
            {
                m_ControllerWasEnabled = m_Controller.enabled;
                m_Controller.ResetMotion();
                m_Controller.enabled = false;
            }

            EnsurePlushies();
            ResetPlushies();
            m_ClawXZ = Vector2.zero;
            m_ClawY = ClawTopY;
            SyncClawTransform();

            m_HUD.SetPrompt(false);
            m_HUD.ShowGame(true);
            m_HUD.UpdateScoreboard(GrabbedCount, PlaysLeft, m_Collection.Count);
            CreateClawCamera();
            UpdateClawCamera();
            BeginAiming();
            return true;
        }

        public void Exit()
        {
            if (!IsActive) return;
            IsActive = false;
            s_ActiveCount = Mathf.Max(0, s_ActiveCount - 1);
            s_LastExitFrame = Time.frameCount;
            CurrentPhase = BoothPhase.Idle;
            m_HeldPlushie = null;

            DestroyClawCamera();
            if (m_Controller != null) m_Controller.enabled = m_ControllerWasEnabled;
            if (m_HUD != null) m_HUD.ShowGame(false);
        }

        private void BeginAiming()
        {
            CurrentPhase = BoothPhase.Aiming;
            m_HeldPlushie = null;
            m_HUD.SetPhase(BoothPhase.Aiming);
        }

        private void UpdateActiveClaw()
        {
            UpdateClawCamera();
            switch (CurrentPhase)
            {
                case BoothPhase.Aiming:
                    Vector2 move = ReadMoveInput();
                    if (move.sqrMagnitude > 0.001f)
                    {
                        var (cx, cz) = FestivalBoothRules.ClampClaw(
                            m_ClawXZ.x + move.x * FestivalBoothRules.ClawMoveSpeed * Time.deltaTime,
                            m_ClawXZ.y + move.y * FestivalBoothRules.ClawMoveSpeed * Time.deltaTime);
                        m_ClawXZ = new Vector2(cx, cz);
                        SyncClawTransform();
                    }
                    if (WasActionPressed()) HandleGrabInput();
                    break;

                case BoothPhase.Lowering:
                    m_ClawY = Mathf.MoveTowards(m_ClawY, ClawGrabY, 2.2f * Time.deltaTime);
                    SyncClawTransform();
                    if (Mathf.Approximately(m_ClawY, ClawGrabY))
                    {
                        TryGripNearestPlushie();
                        CurrentPhase = BoothPhase.Lifting;
                        m_HUD.SetPhase(BoothPhase.Lifting);
                    }
                    break;

                case BoothPhase.Lifting:
                    m_ClawY = Mathf.MoveTowards(m_ClawY, ClawTopY, 1.9f * Time.deltaTime);
                    SyncClawTransform();
                    if (m_HeldPlushie != null && m_HeldPlushie.Go != null)
                    {
                        m_HeldPlushie.Go.transform.position = m_ClawHead.position + Vector3.down * 0.28f;
                    }
                    if (Mathf.Approximately(m_ClawY, ClawTopY))
                    {
                        CurrentPhase = BoothPhase.Returning;
                        m_HUD.SetPhase(BoothPhase.Returning);
                    }
                    break;

                case BoothPhase.Returning:
                    Vector2 chute = new Vector2(-FestivalBoothRules.CabinetHalfWidth * 0.8f, -FestivalBoothRules.CabinetHalfDepth * 0.7f);
                    m_ClawXZ = Vector2.MoveTowards(m_ClawXZ, chute, 2.1f * Time.deltaTime);
                    SyncClawTransform();
                    if (m_HeldPlushie != null && m_HeldPlushie.Go != null)
                    {
                        m_HeldPlushie.Go.transform.position = m_ClawHead.position + Vector3.down * 0.28f;
                    }
                    if (Vector2.Distance(m_ClawXZ, chute) < 0.03f)
                    {
                        CompleteGrabAttempt();
                    }
                    break;
            }
        }

        private void HandleGrabInput()
        {
            if (!IsActive || CurrentPhase != BoothPhase.Aiming || m_LastActionFrame == Time.frameCount) return;
            m_LastActionFrame = Time.frameCount;
            PlaysLeft = Mathf.Max(0, PlaysLeft - 1);
            m_HUD.UpdateScoreboard(GrabbedCount, PlaysLeft, m_Collection.Count);
            CurrentPhase = BoothPhase.Lowering;
            m_HUD.SetPhase(BoothPhase.Lowering);
        }

        private void TryGripNearestPlushie()
        {
            var available = new List<PlushieSlot>();
            var coords = new List<(float x, float z)>();
            for (int i = 0; i < m_Plushies.Count; i++)
            {
                var p = m_Plushies[i];
                if (p.Grabbed || p.Go == null) continue;
                available.Add(p);
                coords.Add((p.BaseLocalPos.x, p.BaseLocalPos.z));
            }
            int idx = FestivalBoothRules.FindNearestPlushie(m_ClawXZ.x, m_ClawXZ.y, coords.ToArray());
            if (idx < 0) return;

            float dx = coords[idx].x - m_ClawXZ.x;
            float dz = coords[idx].z - m_ClawXZ.y;
            float chance = FestivalBoothRules.GrabSuccessChance(Mathf.Sqrt(dx * dx + dz * dz));
            if (UnityEngine.Random.value <= chance)
            {
                m_HeldPlushie = available[idx];
                m_HeldPlushie.Grabbed = true;
            }
        }

        private void CompleteGrabAttempt()
        {
            if (m_HeldPlushie != null)
            {
                if (m_HeldPlushie.Go != null) m_HeldPlushie.Go.SetActive(false);
                GrabbedCount++;
                bool isNew = m_Collection.Add(m_HeldPlushie.Def.Id);
                if (isNew)
                {
                    PlayerPrefs.SetString(CollectionKey, SerializeSet(m_Collection));
                    PlayerPrefs.Save();
                }
                if (m_HeldPlushie.Def.GoldReward > 0 && IUHGuardianInventory.Instance != null)
                {
                    IUHGuardianInventory.Instance.AddGold(m_HeldPlushie.Def.GoldReward);
                }
                string tag = isNew ? " [MỚI!]" : string.Empty;
                m_HUD.ShowResult($"GẮP TRÚNG {m_HeldPlushie.Def.DisplayName}{tag}!\n+{m_HeldPlushie.Def.GoldReward} VÀNG",
                    new Color(0.24f, 0.94f, 0.45f));
                m_HeldPlushie = null;
            }
            else
            {
                m_HUD.ShowResult("TRƯỢT RỒI! Thử căn lại chính giữa!", new Color(0.95f, 0.40f, 0.30f), 1.6f);
            }

            m_HUD.UpdateScoreboard(GrabbedCount, PlaysLeft, m_Collection.Count);
            if (PlaysLeft <= 0)
            {
                Exit();
            }
            else
            {
                BeginAiming();
            }
        }

        private void SyncClawTransform()
        {
            if (m_ClawHead == null) return;
            m_ClawHead.localPosition = new Vector3(m_ClawXZ.x, m_ClawY, m_ClawXZ.y);
        }

        private void EnsurePlushies()
        {
            if (m_Plushies.Count > 0 || m_CabinetInterior == null) return;

            Color[] colors =
            {
                new Color(0.75f, 0.45f, 0.22f), new Color(0.95f, 0.65f, 0.25f), new Color(1f, 0.88f, 0.24f),
                new Color(0.24f, 0.78f, 0.34f), new Color(0.86f, 0.72f, 0.52f), new Color(0.62f, 0.74f, 0.88f),
                new Color(0.96f, 0.44f, 0.16f), new Color(0.66f, 0.70f, 0.76f), new Color(0.94f, 0.64f, 0.16f),
                new Color(0.94f, 0.94f, 0.96f), new Color(0.22f, 0.34f, 0.56f), new Color(0.98f, 0.58f, 0.72f),
                new Color(0.98f, 0.92f, 0.96f), new Color(0.24f, 0.66f, 0.90f), new Color(0.88f, 0.44f, 0.96f)
            };

            int cols = 5;
            for (int i = 0; i < FestivalBoothRules.Plushies.Length; i++)
            {
                int row = i / cols;
                int col = i % cols;
                float x = -0.72f + col * 0.36f;
                float z = -0.45f + row * 0.45f;
                Vector3 localPos = new Vector3(x, 1.05f, z);

                GameObject go;
                if (m_PlushiePrefabs != null && m_PlushiePrefabs.Length > 0 && m_PlushiePrefabs[i % m_PlushiePrefabs.Length] != null)
                {
                    go = new GameObject("Plushie_" + FestivalBoothRules.Plushies[i].Id);
                    go.transform.SetParent(m_CabinetInterior, false);
                    go.transform.localPosition = localPos;
                    var model = Instantiate(m_PlushiePrefabs[i % m_PlushiePrefabs.Length], go.transform, false);
                    NormalizePlushieModel(model, 0.28f);
                    EnsureUrpMaterials(model, colors[i % colors.Length]);
                }
                else
                {
                    go = CreateCutePlushie(
                        "Plushie_" + FestivalBoothRules.Plushies[i].Id,
                        m_CabinetInterior,
                        localPos,
                        colors[i % colors.Length],
                        i);
                }

                m_Plushies.Add(new PlushieSlot
                {
                    Go = go,
                    Def = FestivalBoothRules.Plushies[i],
                    BaseLocalPos = localPos,
                    Grabbed = false
                });
            }
        }

        private void ResetPlushies()
        {
            for (int i = 0; i < m_Plushies.Count; i++)
            {
                var p = m_Plushies[i];
                p.Grabbed = false;
                if (p.Go != null)
                {
                    p.Go.SetActive(true);
                    p.Go.transform.localPosition = p.BaseLocalPos;
                }
            }
        }

        private Vector2 ReadMoveInput()
        {
            Vector2 v = m_HUD != null ? m_HUD.MoveInput : Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y += 1f;
            }
#endif
            return Vector2.ClampMagnitude(v, 1f);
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
                || IUHPenaltyPitch.BlocksExplorationInput
                || IUHFountainFishing.BlocksExplorationInput
                || (match3 != null && match3.BlocksExplorationInput);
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

        private static HashSet<string> DeserializeSet(string raw)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(raw)) return set;
            foreach (var p in raw.Split(','))
            {
                string t = p.Trim();
                if (!string.IsNullOrEmpty(t)) set.Add(t);
            }
            return set;
        }

        private static string SerializeSet(HashSet<string> set)
        {
            var list = new List<string>(set);
            list.Sort(StringComparer.Ordinal);
            return string.Join(",", list);
        }

        private void CreateClawCamera()
        {
            DestroyClawCamera();
            var camGo = new GameObject("ClawMachineCamera");
            m_ClawCamera = camGo.AddComponent<Camera>();
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                m_ClawCamera.clearFlags = mainCam.clearFlags;
                m_ClawCamera.backgroundColor = mainCam.backgroundColor;
                m_ClawCamera.cullingMask = mainCam.cullingMask;
                m_ClawCamera.nearClipPlane = 0.08f;
                m_ClawCamera.farClipPlane = mainCam.farClipPlane;
                m_ClawCamera.depth = mainCam.depth + 5f;
            }
            else
            {
                m_ClawCamera.depth = 10f;
            }
            m_ClawCamera.fieldOfView = 48f;
        }

        private void UpdateClawCamera()
        {
            if (m_ClawCamera == null || m_CabinetInterior == null) return;
            Transform t = m_CabinetInterior;
            Vector3 front = -t.forward;
            Vector3 focus = t.position + Vector3.up * 1.48f;
            Vector3 camPos = focus + front * 2.55f + Vector3.up * 0.55f;
            m_ClawCamera.transform.position = camPos;
            m_ClawCamera.transform.LookAt(focus, Vector3.up);
        }

        private void DestroyClawCamera()
        {
            if (m_ClawCamera != null)
            {
                Destroy(m_ClawCamera.gameObject);
                m_ClawCamera = null;
            }
        }

        private static void NormalizePlushieModel(GameObject model, float targetSize)
        {
            if (model == null) return;
            var cols = model.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null) Destroy(cols[i]);
            }
            var rbs = model.GetComponentsInChildren<Rigidbody>(true);
            for (int i = 0; i < rbs.Length; i++)
            {
                if (rbs[i] != null) Destroy(rbs[i]);
            }
            var rends = model.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) return;
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            float maxExtent = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (maxExtent > 0.001f)
            {
                float s = targetSize / maxExtent;
                model.transform.localScale *= s;
            }
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }

        private GameObject CreateCutePlushie(string name, Transform parent, Vector3 localPos, Color bodyCol, int variant)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            Color bellyCol = Color.Lerp(bodyCol, Color.white, 0.55f);
            AddPlushPart(root, PrimitiveType.Sphere, new Vector3(0f, 0.08f, 0f), new Vector3(0.20f, 0.19f, 0.18f), bodyCol);
            AddPlushPart(root, PrimitiveType.Sphere, new Vector3(0f, 0.07f, -0.04f), new Vector3(0.14f, 0.13f, 0.12f), bellyCol);
            AddPlushPart(root, PrimitiveType.Sphere, new Vector3(0f, 0.21f, 0f), new Vector3(0.17f, 0.16f, 0.16f), bodyCol);

            bool longEars = variant % 3 == 1;
            Vector3 earScale = longEars ? new Vector3(0.05f, 0.11f, 0.04f) : new Vector3(0.06f, 0.06f, 0.04f);
            float earY = longEars ? 0.31f : 0.28f;
            AddPlushPart(root, PrimitiveType.Sphere, new Vector3(-0.065f, earY, 0f), earScale, bodyCol);
            AddPlushPart(root, PrimitiveType.Sphere, new Vector3(0.065f, earY, 0f), earScale, bodyCol);

            Color eyeCol = new Color(0.08f, 0.08f, 0.10f);
            AddPlushPart(root, PrimitiveType.Sphere, new Vector3(-0.035f, 0.225f, -0.072f), new Vector3(0.025f, 0.028f, 0.02f), eyeCol);
            AddPlushPart(root, PrimitiveType.Sphere, new Vector3(0.035f, 0.225f, -0.072f), new Vector3(0.025f, 0.028f, 0.02f), eyeCol);
            AddPlushPart(root, PrimitiveType.Sphere, new Vector3(0f, 0.195f, -0.082f), new Vector3(0.032f, 0.024f, 0.02f), new Color(0.98f, 0.45f, 0.55f));
            return root;
        }

        private void AddPlushPart(GameObject parent, PrimitiveType type, Vector3 pos, Vector3 scale, Color color)
        {
            var part = GameObject.CreatePrimitive(type);
            part.transform.SetParent(parent.transform, false);
            part.transform.localPosition = pos;
            part.transform.localScale = scale;
            var col = part.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mr = part.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit");
                if (urp != null)
                {
                    var mat = new Material(urp);
                    mat.SetColor("_BaseColor", color);
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.25f);
                    mr.sharedMaterial = mat;
                    m_RuntimeMats.Add(mat);
                }
                else
                {
                    mr.material.color = color;
                }
            }
        }

        private void EnsureUrpMaterials(GameObject root, Color fallbackColor)
        {
            if (root == null) return;
            Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit");
            if (urp == null) return;
            var rends = root.GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < rends.Length; r++)
            {
                var rend = rends[r];
                if (rend == null) continue;
                var mats = rend.sharedMaterials;
                bool changed = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material src = mats[m];
                    if (src != null && src.shader != null && src.shader.name.Contains("Universal Render Pipeline")) continue;
                    var fixedMat = new Material(urp);
                    Texture tex = src != null && src.HasProperty("_MainTex") ? src.GetTexture("_MainTex") : null;
                    if (tex != null)
                    {
                        fixedMat.SetTexture("_BaseMap", tex);
                        fixedMat.SetColor("_BaseColor", Color.white);
                    }
                    else
                    {
                        fixedMat.SetColor("_BaseColor", fallbackColor);
                    }
                    mats[m] = fixedMat;
                    m_RuntimeMats.Add(fixedMat);
                    changed = true;
                }
                if (changed) rend.sharedMaterials = mats;
            }
        }
    }
}
