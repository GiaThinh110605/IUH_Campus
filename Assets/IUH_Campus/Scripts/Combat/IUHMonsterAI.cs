using System;
using UnityEngine;
using IUHCampus.Guardian;

namespace IUHCampus.Combat
{
    [RequireComponent(typeof(IUHRealtimeMonsterTarget))]
    public class IUHMonsterAI : MonoBehaviour
    {
        [Header("Movement & Aggro")]
        [SerializeField] private float m_MoveSpeed = 3.2f;
        [SerializeField] private float m_AggroRadius = 18.0f;
        [SerializeField] private float m_AttackDistance = 2.2f;
        [SerializeField] private float m_AttackCooldown = 2.0f;

        [Header("Components")]
        [SerializeField] private Animator m_Animator;
        [SerializeField] private CharacterController m_CharacterController;

        private IUHRealtimeMonsterTarget m_TargetStats;
        private Transform m_PlayerTransform;
        private float m_NextAttackTime = 0f;
        private Vector3 m_SpawnPos;
        private string m_CurrentAnimState = "";
        private bool m_HasAggroed = false;

        private void Start()
        {
            m_SpawnPos = transform.position;
            m_TargetStats = GetComponent<IUHRealtimeMonsterTarget>();
            if (m_TargetStats != null)
            {
                m_TargetStats.OnHpChanged -= OnDamaged;
                m_TargetStats.OnHpChanged += OnDamaged;
            }
            if (m_AggroRadius < 24.0f) m_AggroRadius = 24.0f;
            if (m_MoveSpeed < 4.2f) m_MoveSpeed = 4.2f;
            if (m_Animator == null) m_Animator = GetComponentInChildren<Animator>();
            if (m_CharacterController == null) m_CharacterController = GetComponent<CharacterController>();

            if (m_Animator != null)
            {
                m_Animator.applyRootMotion = false;
            }

            FindPlayer();
        }

        private void OnEnable()
        {
            m_HasAggroed = true;
            if (m_TargetStats != null)
            {
                m_TargetStats.OnHpChanged -= OnDamaged;
                m_TargetStats.OnHpChanged += OnDamaged;
            }
        }

        private void OnDestroy()
        {
            if (m_TargetStats != null) m_TargetStats.OnHpChanged -= OnDamaged;
        }

        private void OnDamaged(int cur, int max)
        {
            if (cur < max) m_HasAggroed = true;
        }

        private void FindPlayer()
        {
            var health = FindAnyObjectByType<IUHPlayerHealth>();
            if (health != null)
            {
                m_PlayerTransform = health.transform;
                return;
            }
            var student = GameObject.Find("Campus Student") ?? GameObject.FindGameObjectWithTag("Player");
            if (student != null) m_PlayerTransform = student.transform;
            else if (Camera.main != null) m_PlayerTransform = Camera.main.transform;
        }

        private void PlayAnim(string stateName, float crossFade = 0.15f)
        {
            if (m_Animator == null) return;
            if (m_CurrentAnimState == stateName) return;

            var info = m_Animator.GetCurrentAnimatorStateInfo(0);
            // Don't interrupt Attack until it's mostly finished
            if ((info.IsName("Attack01") || info.IsName("Attack02") || info.IsName("GetHit")) && info.normalizedTime < 0.8f && stateName != "Death")
            {
                return;
            }

            m_CurrentAnimState = stateName;
            try
            {
                m_Animator.CrossFadeInFixedTime(stateName, crossFade);
            }
            catch
            {
                try { m_Animator.Play(stateName); } catch {}
            }
        }

        private void Update()
        {
            if (m_TargetStats != null && (m_TargetStats.IsDead || m_TargetStats.IsStunned))
                return;

            if (IUHCampus.Guardian.Match3.Match3CombatManager.Instance != null && IUHCampus.Guardian.Match3.Match3CombatManager.Instance.IsCombatActive)
            {
                PlayAnim("Idle", 0.2f);
                return;
            }

            if (IUHCampus.Guardian.Story.IUHStoryDirector.Instance != null && IUHCampus.Guardian.Story.IUHStoryDirector.Instance.IsDialogueBusy)
            {
                PlayAnim("Idle", 0.2f);
                return;
            }

            if (m_PlayerTransform == null)
            {
                FindPlayer();
                if (m_PlayerTransform == null) return;
            }

            Vector3 toPlayer = m_PlayerTransform.position - transform.position;
            toPlayer.y = 0;
            float dist = toPlayer.magnitude;

            if (!m_HasAggroed)
            {
                if (dist > m_AggroRadius)
                {
                    PlayAnim("Idle", 0.2f);
                    return;
                }
                m_HasAggroed = true;
            }

            FacePlayer(toPlayer);
            if (dist > m_AttackDistance) ChasePlayer(toPlayer);
            else TryMeleeAttack();
        }

        private void FacePlayer(Vector3 toPlayer)
        {
            if (toPlayer.sqrMagnitude <= 0.01f) return;
            Quaternion targetRot = Quaternion.LookRotation(toPlayer.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 6f);
        }

        private void ChasePlayer(Vector3 toPlayer)
        {
            Vector3 moveDelta = toPlayer.normalized * (m_MoveSpeed * Time.deltaTime);
            moveDelta.y = -9.81f * Time.deltaTime;

            if (m_CharacterController != null && m_CharacterController.enabled)
                m_CharacterController.Move(moveDelta);
            else
                transform.position += new Vector3(moveDelta.x, 0, moveDelta.z);

            PlayAnim("Run", 0.15f);
        }

        private void TryMeleeAttack()
        {
            if (Time.time >= m_NextAttackTime)
            {
                m_NextAttackTime = Time.time + m_AttackCooldown;
                PlayAnim(UnityEngine.Random.value < 0.5f ? "Attack01" : "Attack02", 0.1f);
                StartCoroutine(PerformMonsterAttackDamage());
            }
            else
            {
                PlayAnim("Idle", 0.2f);
            }
        }

        private System.Collections.IEnumerator PerformMonsterAttackDamage()
        {
            // Wait for weapon swing apex (around 0.35s)
            yield return new WaitForSeconds(0.35f);

            if (m_TargetStats != null && m_TargetStats.IsDead) yield break;
            if (m_PlayerTransform == null) yield break;

            float dist = Vector3.Distance(transform.position, m_PlayerTransform.position);
            if (dist <= m_AttackDistance + 1.5f) // In melee weapon reach
            {
                var playerHealth = m_PlayerTransform.GetComponentInParent<IUHPlayerHealth>()
                    ?? m_PlayerTransform.GetComponentInChildren<IUHPlayerHealth>()
                    ?? FindAnyObjectByType<IUHPlayerHealth>();
                if (playerHealth != null && !playerHealth.IsDead)
                {
                    int dmg = UnityEngine.Random.Range(18, 28);
                    playerHealth.TakeDamage(dmg, transform.position);
                    IUHCombatAudio.PlaySword();
                }
            }
        }
    }
}

