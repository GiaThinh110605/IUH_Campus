using System.Collections.Generic;
using IUHCampus.Core;
using IUHCampus.Guardian.Basketball;
using IUHCampus.Guardian.FestivalBooth;
using IUHCampus.Guardian.Match3;
using IUHCampus.Guardian.PenaltyKick;
using IUHCampus.Guardian.SkyRaid;
using StarterAssets;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace IUHCampus.Guardian.FountainFishing
{
    /// <summary>
    /// Fountain Fishing & Eco-Cleanup minigame: spawns real 3D fish, turtles, and squid swimming
    /// inside the fountain pool. When casting, a fish swims to the bobber and bites it before
    /// the player reels it in.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IUHFountainFishing : MonoBehaviour
    {
        private const string CollectionKey = "IUH_FISHING_COLLECTION";
        private const string EcoCountKey = "IUH_FISHING_ECO_COUNT";
        private const float WaterSurfaceY = 0.62f;

        private sealed class PoolSwimmer
        {
            public GameObject Root;
            public float OrbitRadius;
            public float OrbitAngle;
            public float OrbitSpeed;
            public float SwimDirection;
            public Color BodyColor;
        }

        [SerializeField] private Transform m_FishingSpot;
        [SerializeField] private Transform m_WaterTarget;
        [SerializeField] private float m_SpotRadius = 2.4f;
        [SerializeField] private bool m_FountainRingMode;

        private static int s_ActiveCount;
        private static int s_LastExitFrame = -1;

        public static bool BlocksExplorationInput => s_ActiveCount > 0 || s_LastExitFrame == Time.frameCount;

        public bool IsActive { get; private set; }
        public FishingPhase CurrentPhase { get; private set; } = FishingPhase.Idle;
        public FishingCatchResult LastCatch { get; private set; }

        private Transform m_Player;
        private ThirdPersonController m_Controller;
        private bool m_ControllerWasEnabled;
        private FountainFishingHUD m_HUD;
        private GameObject m_RodRoot;
        private Transform m_RodTip;
        private LineRenderer m_Line;
        private Material m_LineMat;
        private GameObject m_Bobber;
        private GameObject m_CaughtVisual;
        private Vector3 m_CaughtStart;
        private Vector3 m_CaughtEnd;
        private float m_CaughtAnimT;
        private readonly List<PoolSwimmer> m_Swimmers = new List<PoolSwimmer>();
        private PoolSwimmer m_BitingFish;
        private HashSet<string> m_Collection;
        private int m_EcoCount;
        private float m_PhaseStart;
        private float m_BiteWaitSeconds;
        private float m_CursorT = 0.5f;
        private int m_LastActionFrame = -1;

        public void Configure(Transform fishingSpot, Transform waterTarget)
        {
            m_FishingSpot = fishingSpot;
            m_WaterTarget = waterTarget;
        }

        private void Awake()
        {
            m_Collection = FishingRules.DeserializeCollection(PlayerPrefs.GetString(CollectionKey, string.Empty));
            m_EcoCount = PlayerPrefs.GetInt(EcoCountKey, 0);
            m_HUD = FountainFishingHUD.Create();
            m_HUD.OnPromptClicked += HandlePromptClick;
            m_HUD.OnActionClicked += HandleActionInput;
            m_HUD.OnExitClicked += Exit;
            m_HUD.UpdateCollection(m_Collection, m_EcoCount);

            if (m_FountainRingMode) SpawnPoolSwimmers();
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
            CleanupProps();
            DestroySwimmers();
        }

        private void Update()
        {
            UpdatePoolSwimmers();

            if (!IsActive)
            {
                UpdateProximityPrompt();
                return;
            }

            if (m_Player != null && !InSpot(m_Player, 1.8f))
            {
                Exit();
                return;
            }

            if (WasEscapePressed())
            {
                Exit();
                return;
            }

            UpdateActiveFishing();
        }

        private Vector3 FountainCenter()
        {
            if (m_FountainRingMode) return new Vector3(0f, WaterSurfaceY, 0f);
            return m_WaterTarget != null ? m_WaterTarget.position : transform.position + Vector3.forward * 3f;
        }

        private void SpawnPoolSwimmers()
        {
            if (m_Swimmers.Count > 0) return;
            Color[] colors =
            {
                new Color(1f, 0.52f, 0.12f),
                new Color(0.95f, 0.25f, 0.18f),
                new Color(0.18f, 0.78f, 1f),
                new Color(0.96f, 0.84f, 0.24f),
                new Color(0.24f, 0.82f, 0.42f),
                new Color(0.95f, 0.48f, 0.68f)
            };
            Vector3 center = FountainCenter();
            for (int i = 0; i < colors.Length; i++)
            {
                float r = 2.1f + (i % 3) * 0.85f;
                float angle = i * (Mathf.PI * 2f / colors.Length);
                var fishGo = new GameObject($"PoolFish_{i + 1}");
                fishGo.transform.position = center + new Vector3(Mathf.Cos(angle) * r, -0.04f, Mathf.Sin(angle) * r);
                AddPart(fishGo, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.20f, 0.24f, 0.48f), colors[i]);
                var tail = AddPart(fishGo, PrimitiveType.Cube, new Vector3(0f, 0f, -0.28f), new Vector3(0.05f, 0.20f, 0.18f), colors[i]);
                tail.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);

                m_Swimmers.Add(new PoolSwimmer
                {
                    Root = fishGo,
                    OrbitRadius = r,
                    OrbitAngle = angle,
                    OrbitSpeed = 0.45f + (i % 3) * 0.18f,
                    SwimDirection = i % 2 == 0 ? 1f : -1f,
                    BodyColor = colors[i]
                });
            }
        }

        private void UpdatePoolSwimmers()
        {
            if (m_Swimmers.Count == 0) return;
            Vector3 center = FountainCenter();
            for (int i = 0; i < m_Swimmers.Count; i++)
            {
                var s = m_Swimmers[i];
                if (s.Root == null || !s.Root.activeSelf) continue;

                if (s == m_BitingFish && m_Bobber != null &&
                    (CurrentPhase == FishingPhase.WaitingBite || CurrentPhase == FishingPhase.Reeling))
                {
                    Vector3 target = m_Bobber.transform.position;
                    target.y = center.y - 0.04f;
                    Vector3 dir = target - s.Root.transform.position;
                    float dist = dir.magnitude;
                    if (dist > 0.12f)
                    {
                        s.Root.transform.position += dir.normalized * (2.6f * Time.deltaTime);
                        s.Root.transform.rotation = Quaternion.LookRotation(dir.normalized);
                    }
                    else if (CurrentPhase == FishingPhase.WaitingBite)
                    {
                        // Fish reached the bobber -> bite!
                        CurrentPhase = FishingPhase.Reeling;
                        m_PhaseStart = Time.time;
                        m_HUD.SetPhase(FishingPhase.Reeling, 0.5f);
                    }
                    continue;
                }

                s.OrbitAngle += s.OrbitSpeed * s.SwimDirection * Time.deltaTime;
                Vector3 nextPos = center + new Vector3(Mathf.Cos(s.OrbitAngle) * s.OrbitRadius, -0.04f, Mathf.Sin(s.OrbitAngle) * s.OrbitRadius);
                Vector3 moveDir = nextPos - s.Root.transform.position;
                moveDir.y = 0f;
                if (moveDir.sqrMagnitude > 0.0001f)
                {
                    s.Root.transform.rotation = Quaternion.LookRotation(moveDir.normalized);
                }
                s.Root.transform.position = nextPos;
            }
        }

        private void DestroySwimmers()
        {
            for (int i = 0; i < m_Swimmers.Count; i++)
            {
                if (m_Swimmers[i].Root != null) Destroy(m_Swimmers[i].Root);
            }
            m_Swimmers.Clear();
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
            if (IsActive || OtherActivityRunning() || !InSpot(player)) return false;

            m_Player = player;
            IsActive = true;
            s_ActiveCount++;

            m_Controller = player.GetComponent<ThirdPersonController>();
            Vector3 lookPos = FountainCenter();
            Vector3 toWater = lookPos - player.position;
            toWater.y = 0f;
            if (toWater.sqrMagnitude > 0.01f)
            {
                player.rotation = Quaternion.LookRotation(toWater);
                if (m_Controller != null) m_Controller.SetCameraOrientation(toWater.normalized + Vector3.down * 0.16f);
            }

            if (m_Controller != null)
            {
                m_ControllerWasEnabled = m_Controller.enabled;
                m_Controller.ResetMotion();
                m_Controller.enabled = false;
            }

            SpawnRod();
            m_HUD.SetPrompt(false);
            m_HUD.ShowGame(true);
            m_HUD.UpdateCollection(m_Collection, m_EcoCount);
            BeginWaitingBite();
            return true;
        }

        public void Exit()
        {
            if (!IsActive) return;
            IsActive = false;
            s_ActiveCount = Mathf.Max(0, s_ActiveCount - 1);
            s_LastExitFrame = Time.frameCount;
            CurrentPhase = FishingPhase.Idle;
            if (m_BitingFish != null && m_BitingFish.Root != null) m_BitingFish.Root.SetActive(true);
            m_BitingFish = null;

            CleanupProps();
            if (m_Controller != null) m_Controller.enabled = m_ControllerWasEnabled;
            if (m_HUD != null) m_HUD.ShowGame(false);
        }

        private void BeginWaitingBite()
        {
            CurrentPhase = FishingPhase.WaitingBite;
            m_PhaseStart = Time.time;
            m_BiteWaitSeconds = 3.5f; // Fallback timeout if no pool swimmer reaches first
            if (m_CaughtVisual != null) { Destroy(m_CaughtVisual); m_CaughtVisual = null; }
            if (m_BitingFish != null && m_BitingFish.Root != null) m_BitingFish.Root.SetActive(true);
            SpawnBobber();
            if (m_Swimmers.Count > 0)
            {
                m_BitingFish = m_Swimmers[Random.Range(0, m_Swimmers.Count)];
                if (m_BitingFish.Root != null) m_BitingFish.Root.SetActive(true);
            }
            m_HUD.SetPhase(FishingPhase.WaitingBite, 0.5f);
        }

        private void UpdateActiveFishing()
        {
            if (m_Player != null)
            {
                Vector3 toWater = FountainCenter() - m_Player.position;
                toWater.y = 0f;
                if (toWater.sqrMagnitude > 0.01f)
                {
                    m_Player.rotation = Quaternion.LookRotation(toWater);
                }
            }

            UpdateFishingLine();

            switch (CurrentPhase)
            {
                case FishingPhase.WaitingBite:
                    if (m_Bobber != null)
                    {
                        var pos = m_Bobber.transform.position;
                        pos.y = FountainCenter().y + Mathf.Sin(Time.time * 4.5f) * 0.03f;
                        m_Bobber.transform.position = pos;
                    }
                    if (Time.time - m_PhaseStart >= m_BiteWaitSeconds)
                    {
                        CurrentPhase = FishingPhase.Reeling;
                        m_PhaseStart = Time.time;
                        m_HUD.SetPhase(FishingPhase.Reeling, 0.5f);
                    }
                    break;

                case FishingPhase.Reeling:
                    if (m_Bobber != null)
                    {
                        var pos = m_Bobber.transform.position;
                        pos.y = FountainCenter().y - 0.08f + Mathf.Sin(Time.time * 20f) * 0.05f;
                        m_Bobber.transform.position = pos;
                    }
                    m_CursorT = FishingRules.Cursor((Time.time - m_PhaseStart) * (Application.isMobilePlatform ? 0.72f : 1f));
                    m_HUD.SetPhase(FishingPhase.Reeling, m_CursorT);
                    if (WasActionPressed()) HandleActionInput();
                    break;

                case FishingPhase.Result:
                    if (m_CaughtVisual != null)
                    {
                        m_CaughtAnimT = Mathf.Min(1f, m_CaughtAnimT + Time.deltaTime * 1.4f);
                        Vector3 p = Vector3.Lerp(m_CaughtStart, m_CaughtEnd, m_CaughtAnimT);
                        p.y += Mathf.Sin(m_CaughtAnimT * Mathf.PI) * 1.45f;
                        m_CaughtVisual.transform.position = p;
                        m_CaughtVisual.transform.Rotate(0f, 160f * Time.deltaTime, 0f);
                    }
                    if (Time.time - m_PhaseStart >= 2.2f || WasActionPressed())
                    {
                        BeginWaitingBite();
                    }
                    break;
            }
        }

        private void HandleActionInput()
        {
            if (!IsActive || m_LastActionFrame == Time.frameCount) return;
            m_LastActionFrame = Time.frameCount;

            if (CurrentPhase == FishingPhase.Reeling)
            {
                ResolveReel();
            }
            else if (CurrentPhase == FishingPhase.Result)
            {
                BeginWaitingBite();
            }
        }

        private void ResolveReel()
        {
            int seed = Random.Range(0, 10000);
            LastCatch = FishingRules.EvaluateCatch(m_CursorT, seed);
            CurrentPhase = FishingPhase.Result;
            m_PhaseStart = Time.time;
            m_HUD.SetPhase(FishingPhase.Result, m_CursorT);

            if (!LastCatch.Caught)
            {
                m_BitingFish = null;
                m_HUD.ShowResult("HỤT RỒI! Cá bơi mất!", new Color(0.95f, 0.35f, 0.30f));
                return;
            }

            if (m_BitingFish != null && m_BitingFish.Root != null)
            {
                m_BitingFish.Root.SetActive(false);
            }
            SpawnCaughtVisual(LastCatch.Item);

            bool isNew = m_Collection.Add(LastCatch.Item.Id);
            if (isNew)
            {
                PlayerPrefs.SetString(CollectionKey, FishingRules.SerializeCollection(m_Collection));
            }
            if (LastCatch.Item.Category == CatchCategory.TrashEco)
            {
                m_EcoCount++;
                PlayerPrefs.SetInt(EcoCountKey, m_EcoCount);
            }
            PlayerPrefs.Save();

            if (LastCatch.Item.GoldReward > 0 && IUHGuardianInventory.Instance != null)
            {
                IUHGuardianInventory.Instance.AddGold(LastCatch.Item.GoldReward);
            }

            m_HUD.UpdateCollection(m_Collection, m_EcoCount);
            string tag = isNew ? " [MỚI!]" : string.Empty;
            m_HUD.ShowResult($"{LastCatch.Item.DisplayName}{tag}\n+{LastCatch.Item.GoldReward} VÀNG",
                new Color(0.22f, 0.92f, 0.48f));
        }

        private void SpawnRod()
        {
            if (m_RodRoot != null) Destroy(m_RodRoot);
            if (m_Player == null) return;

            m_RodRoot = new GameObject("FishingRod");
            m_RodRoot.transform.SetParent(m_Player, false);
            m_RodRoot.transform.localPosition = new Vector3(0.30f, 1.05f, 0.38f);
            m_RodRoot.transform.localRotation = Quaternion.Euler(46f, 0f, 0f);

            var shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shaft.name = "RodShaft";
            shaft.transform.SetParent(m_RodRoot.transform, false);
            shaft.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            shaft.transform.localScale = new Vector3(0.035f, 0.95f, 0.035f);
            DestroyCollider(shaft);
            SetColor(shaft, new Color(0.48f, 0.28f, 0.12f));

            var tip = new GameObject("RodTip");
            tip.transform.SetParent(m_RodRoot.transform, false);
            tip.transform.localPosition = new Vector3(0f, 1.90f, 0f);
            m_RodTip = tip.transform;

            m_Line = m_RodRoot.AddComponent<LineRenderer>();
            m_Line.positionCount = 2;
            m_Line.startWidth = 0.015f;
            m_Line.endWidth = 0.012f;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            m_LineMat = new Material(shader) { color = Color.white };
            m_Line.sharedMaterial = m_LineMat;
            m_Line.startColor = Color.white;
            m_Line.endColor = new Color(0.85f, 0.95f, 1f);
        }

        private void SpawnBobber()
        {
            if (m_Bobber != null) Destroy(m_Bobber);
            m_Bobber = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            m_Bobber.name = "FishingBobber";
            m_Bobber.transform.localScale = Vector3.one * 0.22f;
            DestroyCollider(m_Bobber);
            SetColor(m_Bobber, new Color(1f, 0.24f, 0.18f));
            m_Bobber.transform.position = GetCastTargetPosition();
        }

        private Vector3 GetCastTargetPosition()
        {
            Vector3 center = FountainCenter();
            if (m_Player == null) return center;
            Vector3 fromCenter = m_Player.position - center;
            fromCenter.y = 0f;
            Vector3 dir = fromCenter.sqrMagnitude > 0.01f ? fromCenter.normalized : Vector3.right;
            // Land inside the blue fountain pool (radius ~3.0m from center)
            Vector3 p = center + dir * 3.0f;
            p.y = center.y;
            return p;
        }

        private void UpdateFishingLine()
        {
            if (m_Line == null || m_RodTip == null) return;
            Vector3 end = m_CaughtVisual != null
                ? m_CaughtVisual.transform.position
                : (m_Bobber != null ? m_Bobber.transform.position : m_RodTip.position);
            m_Line.SetPosition(0, m_RodTip.position);
            m_Line.SetPosition(1, end);
        }

        private void SpawnCaughtVisual(FishingItemDef item)
        {
            if (m_CaughtVisual != null) Destroy(m_CaughtVisual);
            m_CaughtStart = m_Bobber != null ? m_Bobber.transform.position : GetCastTargetPosition();
            m_CaughtEnd = m_Player != null
                ? m_Player.position + m_Player.forward * 1.15f + Vector3.up * 1.35f
                : m_CaughtStart + Vector3.up * 1.5f;
            m_CaughtAnimT = 0f;

            var root = new GameObject("Caught_" + item.Id);
            root.transform.position = m_CaughtStart;

            if (item.Id == "mini_turtle")
            {
                var shell = AddPart(root, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.44f, 0.24f, 0.52f), new Color(0.18f, 0.58f, 0.24f));
                AddPart(shell, PrimitiveType.Sphere, new Vector3(0f, 0f, 0.58f), new Vector3(0.36f, 0.45f, 0.36f), new Color(0.32f, 0.72f, 0.32f));
                AddPart(root, PrimitiveType.Cube, new Vector3(-0.22f, -0.06f, 0.16f), new Vector3(0.12f, 0.08f, 0.16f), new Color(0.28f, 0.65f, 0.28f));
                AddPart(root, PrimitiveType.Cube, new Vector3(0.22f, -0.06f, 0.16f), new Vector3(0.12f, 0.08f, 0.16f), new Color(0.28f, 0.65f, 0.28f));
                AddPart(root, PrimitiveType.Cube, new Vector3(-0.22f, -0.06f, -0.16f), new Vector3(0.12f, 0.08f, 0.16f), new Color(0.28f, 0.65f, 0.28f));
                AddPart(root, PrimitiveType.Cube, new Vector3(0.22f, -0.06f, -0.16f), new Vector3(0.12f, 0.08f, 0.16f), new Color(0.28f, 0.65f, 0.28f));
            }
            else if (item.Id == "spotted_squid")
            {
                Color squidColor = new Color(0.95f, 0.48f, 0.68f);
                AddPart(root, PrimitiveType.Capsule, new Vector3(0f, 0.14f, 0f), new Vector3(0.26f, 0.28f, 0.26f), squidColor);
                for (int i = 0; i < 4; i++)
                {
                    float angle = i * 90f * Mathf.Deg2Rad;
                    AddPart(root, PrimitiveType.Cylinder, new Vector3(Mathf.Cos(angle) * 0.09f, -0.18f, Mathf.Sin(angle) * 0.09f),
                        new Vector3(0.05f, 0.16f, 0.05f), squidColor);
                }
            }
            else if (item.Id == "crab_red")
            {
                Color crabRed = new Color(0.92f, 0.24f, 0.16f);
                AddPart(root, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.42f, 0.18f, 0.34f), crabRed);
                AddPart(root, PrimitiveType.Sphere, new Vector3(-0.26f, 0.06f, 0.22f), new Vector3(0.14f, 0.12f, 0.18f), crabRed);
                AddPart(root, PrimitiveType.Sphere, new Vector3(0.26f, 0.06f, 0.22f), new Vector3(0.14f, 0.12f, 0.18f), crabRed);
                for (int i = -1; i <= 1; i++)
                {
                    AddPart(root, PrimitiveType.Cube, new Vector3(-0.24f, -0.04f, i * 0.09f), new Vector3(0.18f, 0.04f, 0.04f), crabRed);
                    AddPart(root, PrimitiveType.Cube, new Vector3(0.24f, -0.04f, i * 0.09f), new Vector3(0.18f, 0.04f, 0.04f), crabRed);
                }
            }
            else if (item.Category == CatchCategory.TrashEco)
            {
                AddPart(root, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.18f, 0.26f, 0.18f), new Color(0.45f, 0.85f, 0.98f));
                AddPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.28f, 0f), new Vector3(0.09f, 0.06f, 0.09f), new Color(0.95f, 0.25f, 0.22f));
            }
            else if (item.Category == CatchCategory.MysteryBox)
            {
                AddPart(root, PrimitiveType.Cube, Vector3.zero, new Vector3(0.38f, 0.34f, 0.38f), new Color(1f, 0.80f, 0.20f));
                AddPart(root, PrimitiveType.Cube, Vector3.zero, new Vector3(0.40f, 0.08f, 0.40f), new Color(0.92f, 0.18f, 0.22f));
            }
            else
            {
                Color fishColor = item.Id == "jade_dragon" ? new Color(0.16f, 0.92f, 0.62f)
                    : (item.Id == "neon_iuh" ? new Color(0.18f, 0.78f, 1f)
                    : (item.Id == "carp_silver" ? new Color(0.84f, 0.88f, 0.94f)
                    : new Color(1f, 0.56f, 0.12f)));
                AddPart(root, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.22f, 0.28f, 0.54f), fishColor);
                var tail = AddPart(root, PrimitiveType.Cube, new Vector3(0f, 0f, -0.32f), new Vector3(0.06f, 0.24f, 0.20f), fishColor);
                tail.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
            }

            m_CaughtVisual = root;
        }

        private static GameObject AddPart(GameObject parent, PrimitiveType type, Vector3 localPos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            DestroyCollider(go);
            SetColor(go, color);
            return go;
        }

        private static void DestroyCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
        }

        private static void SetColor(GameObject go, Color color)
        {
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.material.color = color;
        }

        private void CleanupProps()
        {
            if (m_RodRoot != null) { Destroy(m_RodRoot); m_RodRoot = null; m_RodTip = null; m_Line = null; }
            if (m_LineMat != null) { Destroy(m_LineMat); m_LineMat = null; }
            if (m_Bobber != null) { Destroy(m_Bobber); m_Bobber = null; }
            if (m_CaughtVisual != null) { Destroy(m_CaughtVisual); m_CaughtVisual = null; }
        }

        private bool InSpot(Transform player, float scale = 1f)
        {
            if (player == null) return false;
            if (m_FountainRingMode)
            {
                float distFromCenter = Vector2.Distance(new Vector2(player.position.x, player.position.z), Vector2.zero);
                if (distFromCenter <= 8.5f * scale) return true;
            }
            Vector3 anchor = m_FishingSpot != null ? m_FishingSpot.position : transform.position;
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
                || IUHPenaltyPitch.BlocksExplorationInput
                || (match3 != null && match3.BlocksExplorationInput);
        }

        private static bool WasInteractPressed() => IUHInputHelper.IsInteractKeyDown();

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
