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
        private const string OwnedRodsKey = "IUH_FISHING_RODS";
        private const string OwnedLuresKey = "IUH_FISHING_LURES";
        private const string EquippedRodKey = "IUH_FISHING_CUR_ROD";
        private const string EquippedLureKey = "IUH_FISHING_CUR_LURE";
        private const float WaterSurfaceY = 0.65f;
        private static readonly Vector3 ActualFountainCenter = new Vector3(0f, WaterSurfaceY, 10.0f);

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

        [Header("3D Models (CuteFish Pack)")]
        [SerializeField] private GameObject m_RodPrefab;
        [SerializeField] private GameObject m_LurePrefab;
        [SerializeField] private GameObject[] m_FishPrefabs;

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
        private Camera m_FishingCamera;
        private readonly List<Material> m_RuntimeMats = new List<Material>();
        private Vector3 m_CaughtStart;
        private Vector3 m_CaughtEnd;
        private float m_CaughtAnimT;
        private float m_CastAnimT = 1f;
        private Vector3 m_CastStart;
        private Vector3 m_CastEnd;
        private readonly List<PoolSwimmer> m_Swimmers = new List<PoolSwimmer>();
        private PoolSwimmer m_BitingFish;
        private HashSet<string> m_Collection;
        private HashSet<string> m_OwnedRods;
        private HashSet<string> m_OwnedLures;
        private int m_EquippedRod;
        private int m_EquippedLure;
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
            m_OwnedRods = FishingRules.DeserializeCollection(PlayerPrefs.GetString(OwnedRodsKey, "rod_bamboo"));
            m_OwnedLures = FishingRules.DeserializeCollection(PlayerPrefs.GetString(OwnedLuresKey, "lure_red"));
            m_EquippedRod = Mathf.Clamp(PlayerPrefs.GetInt(EquippedRodKey, 0), 0, FishingRules.Rods.Length - 1);
            m_EquippedLure = Mathf.Clamp(PlayerPrefs.GetInt(EquippedLureKey, 0), 0, FishingRules.Lures.Length - 1);
            m_EcoCount = PlayerPrefs.GetInt(EcoCountKey, 0);
            m_HUD = FountainFishingHUD.Create();
            m_HUD.OnPromptClicked += HandlePromptClick;
            m_HUD.OnActionClicked += HandleActionInput;
            m_HUD.OnExitClicked += Exit;
            m_HUD.OnBuyOrEquipRod += HandleBuyOrEquipRod;
            m_HUD.OnBuyOrEquipLure += HandleBuyOrEquipLure;
            m_HUD.UpdateCollection(m_Collection, m_EcoCount);
            RefreshShopHUD();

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
                m_HUD.OnBuyOrEquipRod -= HandleBuyOrEquipRod;
                m_HUD.OnBuyOrEquipLure -= HandleBuyOrEquipLure;
                Destroy(m_HUD.gameObject);
            }
            CleanupProps();
            DestroySwimmers();
            DestroyFishingCamera();
            CleanupRuntimeMaterials();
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
            if (m_FountainRingMode) return ActualFountainCenter;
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
                GameObject fishGo;
                if (m_FishPrefabs != null && m_FishPrefabs.Length > 0 && m_FishPrefabs[i % m_FishPrefabs.Length] != null)
                {
                    fishGo = Instantiate(m_FishPrefabs[i % m_FishPrefabs.Length]);
                    fishGo.name = $"PoolFish_{i + 1}";
                    fishGo.transform.localScale = Vector3.one * 0.24f;
                    StripAllColliders(fishGo);
                    EnsureUrpMaterials(fishGo, colors[i]);
                }
                else
                {
                    fishGo = new GameObject($"PoolFish_{i + 1}");
                    AddPart(fishGo, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.20f, 0.24f, 0.48f), colors[i]);
                    var tail = AddPart(fishGo, PrimitiveType.Cube, new Vector3(0f, 0f, -0.28f), new Vector3(0.05f, 0.20f, 0.18f), colors[i]);
                    tail.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
                }
                fishGo.transform.position = center + new Vector3(Mathf.Cos(angle) * r, -0.04f, Mathf.Sin(angle) * r);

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
            CreateFishingCamera();
            UpdateFishingCamera();
            m_HUD.SetPrompt(false);
            m_HUD.ShowGame(true);
            m_HUD.UpdateCollection(m_Collection, m_EcoCount);
            RefreshShopHUD();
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
            DestroyFishingCamera();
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

            UpdateFishingCamera();
            UpdateFishingLine();

            switch (CurrentPhase)
            {
                case FishingPhase.WaitingBite:
                    if (m_CastAnimT < 1f)
                    {
                        m_CastAnimT = Mathf.Min(1f, m_CastAnimT + Time.deltaTime / 0.48f);
                        if (m_RodRoot != null)
                        {
                            float pitch = m_CastAnimT < 0.30f
                                ? Mathf.Lerp(46f, 10f, m_CastAnimT / 0.30f)
                                : Mathf.Lerp(10f, 64f, (m_CastAnimT - 0.30f) / 0.70f);
                            m_RodRoot.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                        }
                        if (m_Bobber != null)
                        {
                            Vector3 p = Vector3.Lerp(m_CastStart, m_CastEnd, m_CastAnimT);
                            p.y += Mathf.Sin(m_CastAnimT * Mathf.PI) * 1.15f;
                            m_Bobber.transform.position = p;
                        }
                    }
                    else
                    {
                        if (m_RodRoot != null) m_RodRoot.transform.localRotation = Quaternion.Euler(46f, 0f, 0f);
                        if (m_Bobber != null)
                        {
                            var pos = m_Bobber.transform.position;
                            pos.y = FountainCenter().y + Mathf.Sin(Time.time * 4.5f) * 0.03f;
                            m_Bobber.transform.position = pos;
                        }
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
            float greenBonus = FishingRules.Rods[m_EquippedRod].GreenBonus;
            LastCatch = FishingRules.EvaluateCatch(m_CursorT, seed, greenBonus);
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

            float mult = FishingRules.Lures[m_EquippedLure].GoldMultiplier;
            int goldAwarded = Mathf.RoundToInt(LastCatch.Item.GoldReward * mult);
            if (goldAwarded > 0 && IUHGuardianInventory.Instance != null)
            {
                IUHGuardianInventory.Instance.AddGold(goldAwarded);
            }

            m_HUD.UpdateCollection(m_Collection, m_EcoCount);
            RefreshShopHUD();
            string tag = isNew ? " [MỚI!]" : string.Empty;
            m_HUD.ShowResult($"{LastCatch.Item.DisplayName}{tag}\n+{goldAwarded} VÀNG",
                new Color(0.22f, 0.92f, 0.48f));
        }

        private void HandleBuyOrEquipRod(int index)
        {
            if (index < 0 || index >= FishingRules.Rods.Length) return;
            var rod = FishingRules.Rods[index];
            bool owned = rod.PriceGold == 0 || m_OwnedRods.Contains(rod.Id);
            if (!owned)
            {
                if (IUHGuardianInventory.Instance == null || !IUHGuardianInventory.Instance.TrySpendGold(rod.PriceGold))
                {
                    m_HUD.ShowResult($"KHÔNG ĐỦ VÀNG! Cần {rod.PriceGold}G", new Color(0.95f, 0.35f, 0.30f), 1.6f);
                    return;
                }
                m_OwnedRods.Add(rod.Id);
                PlayerPrefs.SetString(OwnedRodsKey, FishingRules.SerializeCollection(m_OwnedRods));
            }
            m_EquippedRod = index;
            PlayerPrefs.SetInt(EquippedRodKey, m_EquippedRod);
            PlayerPrefs.Save();
            RefreshShopHUD();
            if (IsActive) SpawnRod();
            m_HUD.ShowResult($"ĐÃ TRANG BỊ {rod.DisplayName.ToUpper()}!", new Color(0.24f, 0.92f, 0.48f), 1.4f);
        }

        private void HandleBuyOrEquipLure(int index)
        {
            if (index < 0 || index >= FishingRules.Lures.Length) return;
            var lure = FishingRules.Lures[index];
            bool owned = lure.PriceGold == 0 || m_OwnedLures.Contains(lure.Id);
            if (!owned)
            {
                if (IUHGuardianInventory.Instance == null || !IUHGuardianInventory.Instance.TrySpendGold(lure.PriceGold))
                {
                    m_HUD.ShowResult($"KHÔNG ĐỦ VÀNG! Cần {lure.PriceGold}G", new Color(0.95f, 0.35f, 0.30f), 1.6f);
                    return;
                }
                m_OwnedLures.Add(lure.Id);
                PlayerPrefs.SetString(OwnedLuresKey, FishingRules.SerializeCollection(m_OwnedLures));
            }
            m_EquippedLure = index;
            PlayerPrefs.SetInt(EquippedLureKey, m_EquippedLure);
            PlayerPrefs.Save();
            RefreshShopHUD();
            m_HUD.ShowResult($"ĐÃ TRANG BỊ {lure.DisplayName.ToUpper()}!", new Color(0.24f, 0.92f, 0.48f), 1.4f);
        }

        private void RefreshShopHUD()
        {
            if (m_HUD == null) return;
            int gold = IUHGuardianInventory.Instance != null ? IUHGuardianInventory.Instance.Gold : 0;
            m_HUD.UpdateShop(gold, m_OwnedRods, m_EquippedRod, m_OwnedLures, m_EquippedLure);
        }

        private void SpawnRod()
        {
            if (m_RodRoot != null) Destroy(m_RodRoot);
            if (m_Player == null) return;

            m_RodRoot = new GameObject("FishingRod");
            m_RodRoot.transform.SetParent(m_Player, false);
            m_RodRoot.transform.localPosition = new Vector3(0.30f, 1.05f, 0.38f);
            m_RodRoot.transform.localRotation = Quaternion.Euler(46f, 0f, 0f);

            var tip = new GameObject("RodTip");
            tip.transform.SetParent(m_RodRoot.transform, false);

            if (m_RodPrefab != null)
            {
                var rodModel = Instantiate(m_RodPrefab, m_RodRoot.transform, false);
                rodModel.transform.localPosition = Vector3.zero;
                rodModel.transform.localRotation = Quaternion.identity;
                rodModel.transform.localScale = Vector3.one * 0.55f;
                StripAllColliders(rodModel);
                EnsureUrpMaterials(rodModel, new Color(0.56f, 0.34f, 0.16f));
                tip.transform.localPosition = new Vector3(0f, 1.75f, 0.15f);
            }
            else
            {
                var shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                shaft.name = "RodShaft";
                shaft.transform.SetParent(m_RodRoot.transform, false);
                shaft.transform.localPosition = new Vector3(0f, 0.95f, 0f);
                shaft.transform.localScale = new Vector3(0.035f, 0.95f, 0.035f);
                DestroyCollider(shaft);
                SetColor(shaft, new Color(0.48f, 0.28f, 0.12f));
                tip.transform.localPosition = new Vector3(0f, 1.90f, 0f);
            }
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
            if (m_LurePrefab != null)
            {
                m_Bobber = Instantiate(m_LurePrefab);
                m_Bobber.name = "FishingBobber";
                m_Bobber.transform.localScale = Vector3.one * 0.28f;
                StripAllColliders(m_Bobber);
                EnsureUrpMaterials(m_Bobber, new Color(1f, 0.28f, 0.22f));
            }
            else
            {
                m_Bobber = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                m_Bobber.name = "FishingBobber";
                m_Bobber.transform.localScale = Vector3.one * 0.22f;
                DestroyCollider(m_Bobber);
                SetColor(m_Bobber, new Color(1f, 0.24f, 0.18f));
            }
            m_CastStart = m_RodTip != null ? m_RodTip.position : transform.position + Vector3.up * 1.5f;
            m_CastEnd = GetCastTargetPosition();
            m_CastAnimT = 0f;
            m_Bobber.transform.position = m_CastStart;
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
            m_CaughtEnd = m_FishingCamera != null
                ? m_FishingCamera.transform.position + m_FishingCamera.transform.forward * 2.0f + m_FishingCamera.transform.up * 0.05f
                : (m_Player != null
                    ? m_Player.position + m_Player.forward * 1.15f + Vector3.up * 1.35f
                    : m_CaughtStart + Vector3.up * 1.5f);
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

                if (m_FishPrefabs != null && m_FishPrefabs.Length > 0)
                {
                    int idx = item.Id == "koi_gold" ? 0
                        : (item.Id == "carp_silver" ? 1
                        : (item.Id == "neon_iuh" ? 2
                        : (item.Id == "jade_dragon" ? 5 : 3)));
                    var prefab = m_FishPrefabs[idx % m_FishPrefabs.Length];
                    if (prefab != null)
                    {
                        var fish = Instantiate(prefab, root.transform, false);
                        fish.transform.localScale = Vector3.one * 0.42f;
                        StripAllColliders(fish);
                        EnsureUrpMaterials(fish, fishColor);
                        m_CaughtVisual = root;
                        return;
                    }
                }
                AddPart(root, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.22f, 0.28f, 0.54f), fishColor);
                var tail = AddPart(root, PrimitiveType.Cube, new Vector3(0f, 0f, -0.32f), new Vector3(0.06f, 0.24f, 0.20f), fishColor);
                tail.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
            }

            m_CaughtVisual = root;
        }

        private static void StripAllColliders(GameObject root)
        {
            if (root == null) return;
            var cols = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null) Destroy(cols[i]);
            }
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
            if (mr == null) return;
            Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit");
            if (mr.sharedMaterial == null || mr.sharedMaterial.shader == null || !mr.sharedMaterial.shader.name.Contains("Universal Render Pipeline"))
            {
                if (urp != null) mr.material = new Material(urp);
            }
            if (mr.material.HasProperty("_BaseColor")) mr.material.SetColor("_BaseColor", color);
            mr.material.color = color;
        }

        private void CreateFishingCamera()
        {
            DestroyFishingCamera();
            var camGo = new GameObject("FishingCamera");
            m_FishingCamera = camGo.AddComponent<Camera>();
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                m_FishingCamera.clearFlags = mainCam.clearFlags;
                m_FishingCamera.backgroundColor = mainCam.backgroundColor;
                m_FishingCamera.cullingMask = mainCam.cullingMask;
                m_FishingCamera.nearClipPlane = 0.1f;
                m_FishingCamera.farClipPlane = mainCam.farClipPlane;
                m_FishingCamera.depth = mainCam.depth + 5f;
            }
            else
            {
                m_FishingCamera.depth = 10f;
            }
            m_FishingCamera.fieldOfView = 54f;
        }

        private void UpdateFishingCamera()
        {
            if (m_FishingCamera == null || m_Player == null) return;
            Vector3 forward = m_Player.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

            Vector3 camPos = m_Player.position + right * 2.05f - forward * 2.15f + Vector3.up * 2.35f;
            Vector3 waterFocus = GetCastTargetPosition();
            Vector3 lookTarget = Vector3.Lerp(m_Player.position + Vector3.up * 1.05f, waterFocus, 0.62f);

            m_FishingCamera.transform.position = camPos;
            m_FishingCamera.transform.LookAt(lookTarget, Vector3.up);
        }

        private void DestroyFishingCamera()
        {
            if (m_FishingCamera != null)
            {
                Destroy(m_FishingCamera.gameObject);
                m_FishingCamera = null;
            }
        }

        private void EnsureUrpMaterials(GameObject root, Color fallbackColor)
        {
            if (root == null) return;
            Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit");
            if (urp == null) return;

            var renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                var rend = renderers[r];
                if (rend == null) continue;
                var mats = rend.sharedMaterials;
                bool changed = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material src = mats[m];
                    bool needsFix = src == null || src.shader == null
                        || src.shader.name == "Standard"
                        || src.shader.name.Contains("Error")
                        || !src.shader.name.Contains("Universal Render Pipeline");
                    if (!needsFix) continue;

                    var fixedMat = new Material(urp);
                    Texture mainTex = null;
                    Color baseCol = fallbackColor;
                    if (src != null)
                    {
                        if (src.HasProperty("_MainTex")) mainTex = src.GetTexture("_MainTex");
                        else if (src.HasProperty("_BaseMap")) mainTex = src.GetTexture("_BaseMap");

                        if (src.HasProperty("_Color")) baseCol = src.GetColor("_Color");
                        else if (src.HasProperty("_BaseColor")) baseCol = src.GetColor("_BaseColor");
                    }
                    if (mainTex != null)
                    {
                        fixedMat.SetTexture("_BaseMap", mainTex);
                        if (fixedMat.HasProperty("_MainTex")) fixedMat.SetTexture("_MainTex", mainTex);
                        fixedMat.SetColor("_BaseColor", Color.white);
                    }
                    else
                    {
                        fixedMat.SetColor("_BaseColor", baseCol);
                    }
                    if (fixedMat.HasProperty("_Smoothness")) fixedMat.SetFloat("_Smoothness", 0.35f);
                    if (fixedMat.HasProperty("_Metallic")) fixedMat.SetFloat("_Metallic", 0.05f);

                    mats[m] = fixedMat;
                    m_RuntimeMats.Add(fixedMat);
                    changed = true;
                }
                if (changed) rend.sharedMaterials = mats;
            }
        }

        private void CleanupRuntimeMaterials()
        {
            for (int i = 0; i < m_RuntimeMats.Count; i++)
            {
                if (m_RuntimeMats[i] != null) Destroy(m_RuntimeMats[i]);
            }
            m_RuntimeMats.Clear();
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
                float distFromCenter = Vector2.Distance(
                    new Vector2(player.position.x, player.position.z),
                    new Vector2(ActualFountainCenter.x, ActualFountainCenter.z));
                if (distFromCenter <= 9.5f * scale) return true;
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
