using System;
using System.Collections;
using System.Collections.Generic;
using IUHCampus.Combat;
using UnityEngine;

namespace IUHCampus.Guardian.SkyRaid
{
    public enum SkyRaidDroneRole { Raider, Boss, Ally }

    /// <summary>
    /// A sky raid drone. Raiders and the boss circle a landmark and shoot it; allies hunt the nearest enemy drone.
    /// Enemy drones carry an <see cref="IUHRealtimeMonsterTarget"/> on a child hitbox, so the player's guns and
    /// anti-air missiles already lock on to them.
    /// </summary>
    public sealed class IUHSkyRaidDrone : MonoBehaviour
    {
        public static readonly List<IUHSkyRaidDrone> Active = new List<IUHSkyRaidDrone>();

        private static readonly Color EnemyLaser = new Color(1f, 0.2f, 0.35f);
        private static readonly Color AllyLaser = new Color(1f, 0.85f, 0.2f);
        private const float LaserSeconds = 0.08f;
        private const float AllyShotAtRange = 30f;
        private const int RaiderShotAtAllyDamage = 6;

        public SkyRaidDroneRole Role { get; private set; }
        public bool IsDead { get; private set; }
        public bool IsEnemy => Role != SkyRaidDroneRole.Ally;
        public IUHSkyRaidTarget Target { get; private set; }
        public IUHRealtimeMonsterTarget Hitbox { get; private set; }
        public int AllyHp { get; private set; }
        public event Action<IUHSkyRaidDrone> Died;

        /// <summary>Where an ally waits when no enemy is up (usually the player).</summary>
        public Transform FollowAnchor { get; set; }

        private LineRenderer m_Laser;
        private float m_LaserOff;
        private float m_NextShot;
        private float m_Angle;
        private float m_Altitude;
        private float m_Radius;
        private float m_Speed;
        private int m_ShotCount;
        private Vector3 m_Velocity;

        public static IUHSkyRaidDrone Spawn(GameObject model, SkyRaidDroneRole role, IUHSkyRaidTarget target, Vector3 at)
        {
            var root = new GameObject($"SkyRaid_{role}");
            root.transform.position = at;
            var drone = root.AddComponent<IUHSkyRaidDrone>();
            drone.Setup(model, role, target);
            return drone;
        }

        private void Setup(GameObject model, SkyRaidDroneRole role, IUHSkyRaidTarget target)
        {
            Role = role;
            Target = target;
            float scale = role == SkyRaidDroneRole.Boss ? SkyRaidRules.BossScale : role == SkyRaidDroneRole.Ally ? SkyRaidRules.AllyScale : 1f;

            var holder = new GameObject("Model").transform;
            holder.SetParent(transform, false);
            if (model != null)
            {
                var visual = Instantiate(model, holder, false);
                visual.SetActive(true);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                foreach (var c in visual.GetComponentsInChildren<Collider>(true)) Destroy(c);
            }
            holder.localScale = Vector3.one * scale;

            Bounds b = new Bounds(transform.position, Vector3.one * 2f * scale);
            bool any = false;
            foreach (var r in holder.GetComponentsInChildren<Renderer>())
            {
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }

            m_Laser = new GameObject("Laser").AddComponent<LineRenderer>();
            m_Laser.transform.SetParent(transform, false);
            m_Laser.useWorldSpace = true;
            m_Laser.positionCount = 2;
            m_Laser.widthMultiplier = role == SkyRaidDroneRole.Boss ? 0.45f : 0.22f;
            m_Laser.material = new Material(Shader.Find("Sprites/Default"));
            m_Laser.startColor = m_Laser.endColor = role == SkyRaidDroneRole.Ally ? AllyLaser : EnemyLaser;
            m_Laser.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m_Laser.enabled = false;

            var rnd = UnityEngine.Random.value;
            m_Angle = rnd * Mathf.PI * 2f;
            m_Altitude = role == SkyRaidDroneRole.Boss ? SkyRaidRules.BossAltitude
                : Mathf.Lerp(SkyRaidRules.RaiderMinAltitude, SkyRaidRules.RaiderMaxAltitude, UnityEngine.Random.value);
            m_Radius = (target != null ? target.OrbitRadius : 12f) + UnityEngine.Random.value * 6f;
            m_Speed = role == SkyRaidDroneRole.Ally ? 16f : role == SkyRaidDroneRole.Boss ? 7f : 11f;
            m_NextShot = Time.time + UnityEngine.Random.value * 0.8f;

            if (role == SkyRaidDroneRole.Ally)
            {
                AllyHp = SkyRaidRules.AllyHp;
                return;
            }

            var hitbox = new GameObject("Hitbox");
            hitbox.transform.SetParent(transform, false);
            hitbox.transform.position = b.center;
            var box = hitbox.AddComponent<BoxCollider>();
            box.size = new Vector3(Mathf.Max(1f, b.size.x), Mathf.Max(1f, b.size.y), Mathf.Max(1f, b.size.z));
            Hitbox = hitbox.AddComponent<IUHRealtimeMonsterTarget>();
            bool boss = role == SkyRaidDroneRole.Boss;
            Hitbox.Configure(boss ? "Trùm Drone GLITCH" : "Drone Tập Kích", boss ? SkyRaidRules.BossHp : SkyRaidRules.RaiderHp,
                boss ? SkyRaidRules.BossGold : SkyRaidRules.RaiderGold);
            Hitbox.OnDefeated += HandleDefeated;
        }

        private void OnEnable() => Active.Add(this);
        private void OnDisable() => Active.Remove(this);

        public void TakeDamage(int damage)
        {
            if (IsDead || damage <= 0) return;
            if (Hitbox != null)
            {
                Hitbox.TakeDamage(damage);
                return;
            }
            AllyHp = Mathf.Max(0, AllyHp - damage);
            if (AllyHp == 0) HandleDefeated();
        }

        private void HandleDefeated()
        {
            if (IsDead) return;
            IsDead = true;
            if (m_Laser != null) m_Laser.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            Active.Remove(this);
            Died?.Invoke(this);
            StartCoroutine(FallAndExplode());
        }

        private IEnumerator FallAndExplode()
        {
            var smoke = Resources.Load<GameObject>("Guardian/VFX/CorruptionSmoke");
            if (smoke != null) Instantiate(smoke, transform.position, Quaternion.identity, transform);
            Vector3 fall = m_Velocity * 0.5f;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                fall += Vector3.down * 9.8f * Time.deltaTime;
                transform.position += fall * Time.deltaTime;
                transform.Rotate(0f, 0f, 360f * Time.deltaTime, Space.Self);
                yield return null;
            }
            var boom = Resources.Load<GameObject>("Guardian/Combat/Defeat");
            if (boom != null)
            {
                var fx = Instantiate(boom, transform.position, Quaternion.identity);
                fx.transform.localScale *= Role == SkyRaidDroneRole.Boss ? 3f : 1.5f;
                Destroy(fx, 3f);
            }
            IUHCombatAudio.PlayBossRoar();
            Destroy(gameObject);
        }

        private void Update()
        {
            if (IsDead) return;
            if (m_Laser.enabled && Time.time >= m_LaserOff) m_Laser.enabled = false;

            Vector3 before = transform.position;
            if (Role == SkyRaidDroneRole.Ally) UpdateAlly();
            else UpdateRaider();

            Vector3 pos = transform.position;
            pos.y = Mathf.Max(SkyRaidRules.MinAltitude, pos.y);
            transform.position = pos;

            m_Velocity = Time.deltaTime > 0f ? (pos - before) / Time.deltaTime : m_Velocity;
            Vector3 flat = new Vector3(m_Velocity.x, 0f, m_Velocity.z);
            if (flat.sqrMagnitude > 0.01f)
            {
                Vector3 right = Vector3.Cross(Vector3.up, flat.normalized);
                float bank = Mathf.Clamp(Vector3.Dot(transform.forward, right) * -60f, -35f, 35f);
                Quaternion look = Quaternion.LookRotation(flat.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, bank);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, 4f * Time.deltaTime);
            }
        }

        private void UpdateRaider()
        {
            Vector3 center = Target != null ? Target.Center : Vector3.zero;
            float altitude = Mathf.Max(m_Altitude, Target != null ? Target.MinAltitude + 1f : 0f);
            m_Angle += m_Speed / Mathf.Max(1f, m_Radius) * Time.deltaTime;
            Vector3 orbit = center + new Vector3(Mathf.Cos(m_Angle), 0f, Mathf.Sin(m_Angle)) * m_Radius
                + Vector3.up * (altitude + Mathf.Sin(Time.time * 1.7f + m_Radius) * 0.8f);
            transform.position = Vector3.MoveTowards(transform.position, orbit, m_Speed * 1.5f * Time.deltaTime);

            bool boss = Role == SkyRaidDroneRole.Boss;
            if (IUHSkyRaidDirector.AnyPaused || Time.time < m_NextShot) return;
            m_NextShot = Time.time + (boss ? SkyRaidRules.BossShotInterval : SkyRaidRules.RaiderShotInterval);
            m_ShotCount++;

            IUHSkyRaidDrone ally = m_ShotCount % 2 == 0 ? Nearest(false, AllyShotAtRange) : null;
            if (ally != null)
            {
                Fire(ally.transform.position);
                ally.TakeDamage(RaiderShotAtAllyDamage);
                return;
            }
            if (Target == null) return;
            if (boss) StartCoroutine(BossVolley());
            else
            {
                Fire(Target.Center + UnityEngine.Random.insideUnitSphere * 2f);
                Target.Hit(SkyRaidRules.RaiderShotDamage);
            }
        }

        private IEnumerator BossVolley()
        {
            for (int i = 0; i < SkyRaidRules.BossVolley && !IsDead && Target != null; i++)
            {
                if (IUHSkyRaidDirector.AnyPaused) yield break;
                Fire(Target.Center + UnityEngine.Random.insideUnitSphere * 3f);
                Target.Hit(SkyRaidRules.BossShotDamage);
                yield return new WaitForSeconds(0.18f);
            }
        }

        private void UpdateAlly()
        {
            IUHSkyRaidDrone enemy = Nearest(true, float.MaxValue);
            Vector3 goal;
            if (enemy != null)
            {
                m_Angle += 1.1f * Time.deltaTime;
                goal = enemy.transform.position + new Vector3(Mathf.Cos(m_Angle), 0.3f, Mathf.Sin(m_Angle)) * 12f;
            }
            else
            {
                Vector3 anchor = FollowAnchor != null ? FollowAnchor.position : transform.position;
                m_Angle += 0.6f * Time.deltaTime;
                goal = anchor + new Vector3(Mathf.Cos(m_Angle) * 6f, SkyRaidRules.MinAltitude + 1f, Mathf.Sin(m_Angle) * 6f);
            }
            transform.position = Vector3.MoveTowards(transform.position, goal, m_Speed * Time.deltaTime);

            if (enemy == null || IUHSkyRaidDirector.AnyPaused || Time.time < m_NextShot) return;
            if (Vector3.Distance(transform.position, enemy.transform.position) > SkyRaidRules.AllyEngageRange) return;
            m_NextShot = Time.time + SkyRaidRules.AllyShotInterval;
            Fire(enemy.Hitbox != null ? enemy.Hitbox.transform.position : enemy.transform.position);
            enemy.TakeDamage(SkyRaidRules.AllyShotDamage);
        }

        private IUHSkyRaidDrone Nearest(bool enemies, float maxRange)
        {
            IUHSkyRaidDrone best = null;
            float bestSq = maxRange * maxRange;
            foreach (var d in Active)
            {
                if (d == this || d.IsDead || d.IsEnemy != enemies) continue;
                float sq = (d.transform.position - transform.position).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = d; }
            }
            return best;
        }

        private void Fire(Vector3 to)
        {
            m_Laser.SetPosition(0, transform.position);
            m_Laser.SetPosition(1, to);
            m_Laser.enabled = true;
            m_LaserOff = Time.time + LaserSeconds;
        }

        private void OnDestroy()
        {
            Active.Remove(this);
            if (Hitbox != null) Hitbox.OnDefeated -= HandleDefeated;
            if (m_Laser != null && m_Laser.sharedMaterial != null) Destroy(m_Laser.sharedMaterial);
        }
    }
}
