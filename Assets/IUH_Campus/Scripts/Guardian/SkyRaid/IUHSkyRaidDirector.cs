using System;
using System.Collections;
using System.Collections.Generic;
using IUHCampus.Guardian.Match3;
using IUHCampus.Guardian.Story;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace IUHCampus.Guardian.SkyRaid
{
    /// <summary>
    /// Free-roam "Tập kích bầu trời": pink raiders attack landmark A, then the green boss attacks landmark B,
    /// while two yellow allies dogfight. Runs only after the story is completed, never during an aftershock,
    /// a match-3 battle, an open shop or dialogue.
    /// </summary>
    public sealed class IUHSkyRaidDirector : MonoBehaviour
    {
        [SerializeField] private GameObject m_RaiderModel;
        [SerializeField] private GameObject m_BossModel;
        [SerializeField] private GameObject m_AllyModel;
        [SerializeField] private Material m_BeaconMaterial;
        [SerializeField] private IUHSkyRaidTarget[] m_Targets = Array.Empty<IUHSkyRaidTarget>();

        /// <summary>Length of the siren and of the boss intro pause. Tests shorten it.</summary>
        public float PhaseDelaySeconds = 2f;
        /// <summary>Replaces the story/combat checks (tests only).</summary>
        public Func<bool> CanStartOverride;
        /// <summary>Tests only: replaces the "player is in a match-3 fight" check that pauses a running raid.</summary>
        public Func<bool> PauseOverride;
        /// <summary>True while a raid runs but the player is in a match-3 fight: drones hold fire.</summary>
        public static bool AnyPaused { get; private set; }

        public static bool AnyRunning { get; private set; }
        public bool IsRunning { get; private set; }
        public SkyRaidSession Session { get; private set; }
        public IUHSkyRaidTarget CurrentTarget { get; private set; }
        public event Action<SkyRaidSession> RaidFinished;

        private readonly List<IUHSkyRaidDrone> m_Spawned = new List<IUHSkyRaidDrone>();
        private readonly List<GameObject> m_HiddenPredators = new List<GameObject>();
        private AftershockSchedule m_Schedule;
        private IUHSkyRaidHUD m_Hud;
        private IUHStoryBeacon m_Beacon;
        private int m_LastTarget = -1;
        private bool m_Finished;

        private void Awake()
        {
            m_Schedule = new AftershockSchedule(() => UnityEngine.Random.value, SkyRaidRules.FirstDelaySeconds,
                SkyRaidRules.IntervalSeconds, SkyRaidRules.IntervalSeconds);
        }

        private static bool Match3Blocks()
        {
            var combat = Match3CombatManager.Instance;
            return combat != null && combat.BlocksExplorationInput;
        }

        private bool CanStart()
        {
            if (m_Targets == null || m_Targets.Length < 2) return false;
            if (CanStartOverride != null) return CanStartOverride();
            var story = IUHStoryDirector.Instance;
            var combat = Match3CombatManager.Instance;
            return Time.timeScale > 0f && story != null && story.IsFreeRoam && !story.IsAftershockActive &&
                !story.IsDialogueBusy && !story.IsShopOpen && (combat == null || !combat.BlocksExplorationInput);
        }

        private void Update()
        {
            if (IsRunning) AnyPaused = PauseOverride != null ? PauseOverride() : Match3Blocks();
            if (!IsRunning && m_Schedule.Tick(Time.deltaTime, CanStart()))
            {
                if (!TryStartRaid()) m_Schedule.Complete();
            }
            if ((Application.isEditor || Debug.isDebugBuild) && DemoKeyPressed()) TryStartRaid();
        }

        private static bool DemoKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.f11Key.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.F11);
#else
            return false;
#endif
        }

        /// <summary>Start a raid now if every safety check passes. Returns false otherwise.</summary>
        public bool TryStartRaid()
        {
            if (IsRunning || AnyRunning || !CanStart()) return false;
            StartCoroutine(RunRaid());
            return true;
        }

        private IUHSkyRaidTarget PickTarget(IUHSkyRaidTarget avoid)
        {
            int index = AftershockSchedule.PickZone(() => UnityEngine.Random.value, m_Targets.Length, m_LastTarget);
            if (m_Targets[index] == avoid) index = (index + 1) % m_Targets.Length;
            m_LastTarget = index;
            return m_Targets[index];
        }

        private IEnumerator RunRaid()
        {
            IsRunning = AnyRunning = true;
            m_Finished = false;
            Session = new SkyRaidSession();
            m_Hud = IUHSkyRaidHUD.Create();
            m_Beacon = IUHStoryBeacon.Create(m_BeaconMaterial);
            HidePredators();

            SetTarget(PickTarget(null));
            Session.Begin();
            m_Hud.Flash(PhaseDelaySeconds + 1f);
            IUHCombatAudio.PlayBossRoar();
            RefreshHud();
            yield return Say(true, $"Phi đội drone của ta đang lao tới {CurrentTarget.DisplayName}! Thử cản xem, Guardian.");
            yield return new WaitForSeconds(PhaseDelaySeconds);
            Session.WarningDone();

            for (int i = 0; i < SkyRaidRules.RaiderCount; i++)
            {
                float angle = i * Mathf.PI * 2f / SkyRaidRules.RaiderCount;
                Vector3 at = CurrentTarget.Center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 60f + Vector3.up * 30f;
                var raider = Track(IUHSkyRaidDrone.Spawn(m_RaiderModel, SkyRaidDroneRole.Raider, CurrentTarget, at));
                raider.Died += _ => { Session.RaiderKilled(); RefreshHud(); };
            }
            for (int i = 0; i < SkyRaidRules.AllyCount; i++) SpawnAlly(i);
            RefreshHud();

            while (Session.Phase == SkyRaidPhase.Raiders) yield return null;

            if (Session.Phase == SkyRaidPhase.BossIntro)
            {
                var bossTarget = PickTarget(CurrentTarget);
                yield return Say(true, $"Ngươi tưởng thế là xong? Trùm của ta đang tới {bossTarget.DisplayName}!");
                m_Hud.Flash(PhaseDelaySeconds);
                yield return new WaitForSeconds(PhaseDelaySeconds);
                SetTarget(bossTarget);
                Session.BossIntroDone();
                var boss = Track(IUHSkyRaidDrone.Spawn(m_BossModel, SkyRaidDroneRole.Boss, CurrentTarget,
                    CurrentTarget.Center + new Vector3(70f, 32f, 0f)));
                boss.Died += _ => { Session.KillBoss(); RefreshHud(); };
                if (boss.Hitbox != null) boss.Hitbox.OnHpChanged += (_, __) => RefreshHud();
                RefreshHud();
                while (Session.Phase == SkyRaidPhase.Boss) yield return null;
            }

            yield return Finish();
        }

        private IEnumerator Finish()
        {
            if (m_Finished) yield break;
            m_Finished = true;
            bool won = Session.Phase == SkyRaidPhase.Victory;
            string place = CurrentTarget != null ? CurrentTarget.DisplayName : "";
            if (won && IUHGuardianInventory.Instance != null) IUHGuardianInventory.Instance.AddGold(Session.BonusGold);
            if (!won && CurrentTarget != null)
            {
                var smoke = Resources.Load<GameObject>("Guardian/VFX/CorruptionSmoke");
                if (smoke != null) Destroy(Instantiate(smoke, CurrentTarget.Center, Quaternion.identity), 20f);
            }
            var reporter = FindAnyObjectByType<IUHGuardianBackendReporter>();
            if (reporter != null && CurrentTarget != null) reporter.ReportSkyRaid(CurrentTarget.TargetId, won);
            RaidFinished?.Invoke(Session);
            m_Hud.SetText(won ? $"BẦU TRỜI ĐÃ SẠCH — +{Session.BonusGold} Vàng" : $"{place.ToUpperInvariant()} ĐÃ GỤC");

            KillAllies();
            yield return Say(!won, won
                ? $"Bầu trời IUH đã sạch! Giữ được {place}, +{SkyRaidRules.DefendBonusGold} Vàng."
                : $"{place} đã gục! Lần sau ngươi sẽ không may mắn vậy đâu.");
            yield return new WaitForSeconds(PhaseDelaySeconds);
            Cleanup();
            m_Schedule.Complete();
        }

        private IUHSkyRaidDrone Track(IUHSkyRaidDrone drone)
        {
            m_Spawned.Add(drone);
            return drone;
        }

        private void SpawnAlly(int slot)
        {
            Transform anchor = FindPlayer();
            Vector3 origin = anchor != null ? anchor.position : CurrentTarget.Center;
            var ally = Track(IUHSkyRaidDrone.Spawn(m_AllyModel, SkyRaidDroneRole.Ally, null,
                origin + new Vector3(slot == 0 ? -4f : 4f, SkyRaidRules.MinAltitude + 1f, 0f)));
            ally.FollowAnchor = anchor;
            ally.Died += _ => StartCoroutine(RespawnAlly(slot));
        }

        private IEnumerator RespawnAlly(int slot)
        {
            yield return new WaitForSeconds(SkyRaidRules.AllyRespawnSeconds);
            if (IsRunning && !Session.IsOver) SpawnAlly(slot);
        }

        private static Transform FindPlayer()
        {
            var student = GameObject.Find("Campus Student");
            if (student != null) return student.transform;
            var tagged = GameObject.FindGameObjectWithTag("Player");
            return tagged != null ? tagged.transform : null;
        }

        private void SetTarget(IUHSkyRaidTarget target)
        {
            if (CurrentTarget != null) CurrentTarget.Damaged -= HandleTargetDamaged;
            CurrentTarget = target;
            CurrentTarget.Damaged += HandleTargetDamaged;
            if (m_Beacon != null) m_Beacon.MoveTo(CurrentTarget.Center);
        }

        private void HandleTargetDamaged(int damage)
        {
            Session?.DamageTarget(damage);
            RefreshHud();
        }

        private void RefreshHud()
        {
            if (m_Hud == null || Session == null || CurrentTarget == null) return;
            string place = CurrentTarget.DisplayName;
            string hp = $"Máu {place}: {Session.TargetHp}%";
            switch (Session.Phase)
            {
                case SkyRaidPhase.Warning:
                    m_Hud.SetText($"TẬP KÍCH BẦU TRỜI\nGLITCH nhắm vào {place}!");
                    break;
                case SkyRaidPhase.Raiders:
                    m_Hud.SetText($"TẬP KÍCH BẦU TRỜI — {place}\nLính: {Session.RaidersLeft}/{SkyRaidRules.RaiderCount}   ·   {hp}");
                    break;
                case SkyRaidPhase.BossIntro:
                    m_Hud.SetText("TRÙM DRONE ĐANG TỚI!");
                    break;
                case SkyRaidPhase.Boss:
                    var boss = m_Spawned.Find(d => d != null && d.Role == SkyRaidDroneRole.Boss);
                    int bossHp = boss != null && boss.Hitbox != null ? boss.Hitbox.CurrentHp : 0;
                    m_Hud.SetText($"TRÙM DRONE — {place}\nTrùm: {bossHp}/{SkyRaidRules.BossHp}   ·   {hp}");
                    break;
            }
        }

        private static IEnumerator Say(bool villain, string line)
        {
            var story = IUHStoryDirector.Instance;
            if (story == null) yield break;
            yield return story.SayAs(new[] { line }, villain);
        }

        private void HidePredators()
        {
            m_HiddenPredators.Clear();
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t.parent == null && t.name.StartsWith("SKY_DRONE_PREDATOR", StringComparison.Ordinal) && t.gameObject.activeSelf)
                {
                    t.gameObject.SetActive(false);
                    m_HiddenPredators.Add(t.gameObject);
                }
            }
        }

        private void KillAllies()
        {
            foreach (var d in m_Spawned)
                if (d != null && d.Role == SkyRaidDroneRole.Ally) Destroy(d.gameObject);
        }

        private void Cleanup()
        {
            foreach (var d in m_Spawned) if (d != null) Destroy(d.gameObject);
            m_Spawned.Clear();
            foreach (var p in m_HiddenPredators) if (p != null) p.SetActive(true);
            m_HiddenPredators.Clear();
            if (CurrentTarget != null) CurrentTarget.Damaged -= HandleTargetDamaged;
            if (m_Hud != null) Destroy(m_Hud.gameObject);
            if (m_Beacon != null) Destroy(m_Beacon.gameObject);
            m_Hud = null;
            m_Beacon = null;
            if (IsRunning) AnyRunning = AnyPaused = false;
            IsRunning = false;
        }

        /// <summary>Stop the raid at once and remove everything it created.</summary>
        public void AbortRaid()
        {
            if (!IsRunning) return;
            StopAllCoroutines();
            Cleanup();
            m_Schedule?.Complete();
        }

        private void OnDisable() => AbortRaid();
    }
}
