using UnityEngine;

namespace IUHCampus.Combat
{
    /// <summary>
    /// Controls natural weapon presentation for the VRoid player:
    /// holsters the blaster diagonally on the back during peaceful exploration/activities,
    /// and smoothly raises a two-handed tactical aiming pose with curled fingers when aiming or firing.
    /// </summary>
    [DefaultExecutionOrder(50)]
    [DisallowMultipleComponent]
    public sealed class IUHBlasterHandPose : MonoBehaviour
    {
        private const string RifleObjectName = "IUH_CYBER_PLASMA_RIFLE";
        private const float DefaultCombatHoldSeconds = 2.6f;

        [Header("Holster (Back of Chest)")]
        [SerializeField] private Vector3 m_HolsterLocalPos = new Vector3(0.01f, 0.04f, -0.155f);
        [SerializeField] private Vector3 m_HolsterLocalEuler = new Vector3(48f, -90f, 0f);

        [Header("Right Hand Grip (J_Bip_R_Hand Local)")]
        [SerializeField] private Vector3 m_HandLocalPos = new Vector3(0.108f, -0.024f, -0.016f);
        // Maps blaster +Z (barrel) -> hand +X (knuckles), +Y (top rail) -> hand +Z (thumb), +X (right) -> hand +Y (back of hand)
        [SerializeField] private Vector3 m_HandLocalEuler = new Vector3(0f, 90f, 90f);
        [SerializeField] private Vector3 m_LeftHandForegripLocal = new Vector3(-0.014f, -0.042f, 0.155f);

        [Header("Two-Handed Aim Stance")]
        [SerializeField] private float m_RightHandForwardOffset = 0.34f;
        [SerializeField] private float m_RightHandDownOffset = 0.072f;
        [SerializeField] private float m_RightHandInwardOffset = 0.015f;
        [SerializeField] private float m_AimBlendInSpeed = 12f;
        [SerializeField] private float m_AimBlendOutSpeed = 5.5f;
        [SerializeField] private bool m_ForceAimPreview = false;

        private Animator m_Animator;
        private Transform m_Rifle;
        private Transform m_Chest;
        private Transform m_RightUpperArm;
        private Transform m_RightLowerArm;
        private Transform m_RightHand;
        private Transform m_LeftUpperArm;
        private Transform m_LeftLowerArm;
        private Transform m_LeftHand;

        private Transform[] m_RightFingerProximal;
        private Transform[] m_RightFingerIntermediate;
        private Transform[] m_RightFingerDistal;
        private Transform m_RightThumbProximal;
        private Transform m_RightThumbIntermediate;
        private Transform m_RightThumbDistal;
        private Transform[] m_LeftFingerProximal;
        private Transform[] m_LeftFingerIntermediate;
        private Transform[] m_LeftFingerDistal;

        private float m_AimWeight;
        private float m_CombatHoldUntil = -10f;
        private float m_Recoil;
        private bool m_IsHolstered;
        private bool m_BonesCached;

        public float AimWeight => m_AimWeight;
        public bool IsHolstered => m_IsHolstered;
        public bool ForceAimPreview
        {
            get => m_ForceAimPreview;
            set => m_ForceAimPreview = value;
        }

        public void NotifyWeaponFired(float holdSeconds = DefaultCombatHoldSeconds, float recoilImpulse = 1f)
        {
            m_CombatHoldUntil = Mathf.Max(m_CombatHoldUntil, Time.time + holdSeconds);
            m_Recoil = Mathf.Clamp01(m_Recoil + recoilImpulse * 0.7f);

            // Ensure muzzle is in front of the player immediately on the first shot from holster.
            if (m_IsHolstered)
            {
                EnsureReferences();
                if (m_Rifle != null && m_RightHand != null)
                {
                    AttachToRightHand();
                    m_AimWeight = Mathf.Max(m_AimWeight, 0.85f);
                    ApplyCombatPose(m_AimWeight);
                }
            }
        }

        /// <summary>Called after IUHOutfitSwapper replaces the VRoid skeleton.</summary>
        public void RebindSkeleton()
        {
            m_BonesCached = false;
            m_Chest = null;
            m_RightUpperArm = m_RightLowerArm = m_RightHand = null;
            m_LeftUpperArm = m_LeftLowerArm = m_LeftHand = null;
            m_RightFingerProximal = m_RightFingerIntermediate = m_RightFingerDistal = null;
            m_LeftFingerProximal = m_LeftFingerIntermediate = m_LeftFingerDistal = null;
            m_RightThumbProximal = m_RightThumbIntermediate = m_RightThumbDistal = null;
            m_IsHolstered = false;
        }

        private void Awake()
        {
            EnsureReferences();
        }

        private void LateUpdate()
        {
            EnsureReferences();
            if (m_Rifle == null || !m_Rifle.gameObject.activeSelf)
            {
                m_AimWeight = Mathf.MoveTowards(m_AimWeight, 0f, Time.deltaTime * m_AimBlendOutSpeed);
                return;
            }

            if (m_RightHand == null || m_RightUpperArm == null || m_RightLowerArm == null)
                return;

            bool wantCombat = ShouldUseCombatPose();
            float speed = wantCombat ? m_AimBlendInSpeed : m_AimBlendOutSpeed;
            m_AimWeight = Mathf.MoveTowards(m_AimWeight, wantCombat ? 1f : 0f, Time.deltaTime * speed);
            m_Recoil = Mathf.MoveTowards(m_Recoil, 0f, Time.deltaTime * 8.5f);

            if (!wantCombat && m_AimWeight <= 0.02f)
            {
                AttachToHolster();
                return;
            }

            AttachToRightHand();
            ApplyCombatPose(Smoothstep01(m_AimWeight));
        }

        private bool ShouldUseCombatPose()
        {
            if (m_ForceAimPreview) return true;

            var combat = IUHCampusCombatManager.Instance;
            if (combat == null) return false;
            if (combat.IsMeleeOnly || combat.IsOnFootCombatBlocked) return false;

            if (combat.IsAiming) return true;
            return Time.time < m_CombatHoldUntil;
        }

        private void EnsureReferences()
        {
            if (m_Animator == null)
                m_Animator = GetComponent<Animator>();

            if (m_Rifle == null)
            {
                m_Rifle = FindDeep(transform, RifleObjectName);
                if (m_Rifle == null)
                {
                    var go = GameObject.Find(RifleObjectName);
                    if (go != null && go.transform.IsChildOf(transform))
                        m_Rifle = go.transform;
                }
            }

            if (m_BonesCached && m_RightHand != null && m_Chest != null)
                return;

            CacheBones();
        }

        private void CacheBones()
        {
            m_BonesCached = false;
            if (m_Animator == null || !m_Animator.isHuman) return;

            m_Chest = m_Animator.GetBoneTransform(HumanBodyBones.Chest)
                      ?? m_Animator.GetBoneTransform(HumanBodyBones.UpperChest)
                      ?? m_Animator.GetBoneTransform(HumanBodyBones.Spine);

            m_RightUpperArm = m_Animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            m_RightLowerArm = m_Animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            m_RightHand = m_Animator.GetBoneTransform(HumanBodyBones.RightHand);

            m_LeftUpperArm = m_Animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            m_LeftLowerArm = m_Animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            m_LeftHand = m_Animator.GetBoneTransform(HumanBodyBones.LeftHand);

            m_RightThumbProximal = m_Animator.GetBoneTransform(HumanBodyBones.RightThumbProximal);
            m_RightThumbIntermediate = m_Animator.GetBoneTransform(HumanBodyBones.RightThumbIntermediate);
            m_RightThumbDistal = m_Animator.GetBoneTransform(HumanBodyBones.RightThumbDistal);

            m_RightFingerProximal = new[]
            {
                m_Animator.GetBoneTransform(HumanBodyBones.RightIndexProximal),
                m_Animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal),
                m_Animator.GetBoneTransform(HumanBodyBones.RightRingProximal),
                m_Animator.GetBoneTransform(HumanBodyBones.RightLittleProximal),
            };
            m_RightFingerIntermediate = new[]
            {
                m_Animator.GetBoneTransform(HumanBodyBones.RightIndexIntermediate),
                m_Animator.GetBoneTransform(HumanBodyBones.RightMiddleIntermediate),
                m_Animator.GetBoneTransform(HumanBodyBones.RightRingIntermediate),
                m_Animator.GetBoneTransform(HumanBodyBones.RightLittleIntermediate),
            };
            m_RightFingerDistal = new[]
            {
                m_Animator.GetBoneTransform(HumanBodyBones.RightIndexDistal),
                m_Animator.GetBoneTransform(HumanBodyBones.RightMiddleDistal),
                m_Animator.GetBoneTransform(HumanBodyBones.RightRingDistal),
                m_Animator.GetBoneTransform(HumanBodyBones.RightLittleDistal),
            };

            m_LeftFingerProximal = new[]
            {
                m_Animator.GetBoneTransform(HumanBodyBones.LeftIndexProximal),
                m_Animator.GetBoneTransform(HumanBodyBones.LeftMiddleProximal),
                m_Animator.GetBoneTransform(HumanBodyBones.LeftRingProximal),
                m_Animator.GetBoneTransform(HumanBodyBones.LeftLittleProximal),
            };
            m_LeftFingerIntermediate = new[]
            {
                m_Animator.GetBoneTransform(HumanBodyBones.LeftIndexIntermediate),
                m_Animator.GetBoneTransform(HumanBodyBones.LeftMiddleIntermediate),
                m_Animator.GetBoneTransform(HumanBodyBones.LeftRingIntermediate),
                m_Animator.GetBoneTransform(HumanBodyBones.LeftLittleIntermediate),
            };
            m_LeftFingerDistal = new[]
            {
                m_Animator.GetBoneTransform(HumanBodyBones.LeftIndexDistal),
                m_Animator.GetBoneTransform(HumanBodyBones.LeftMiddleDistal),
                m_Animator.GetBoneTransform(HumanBodyBones.LeftRingDistal),
                m_Animator.GetBoneTransform(HumanBodyBones.LeftLittleDistal),
            };

            m_BonesCached = m_RightHand != null && m_Chest != null;
        }

        private void AttachToHolster()
        {
            if (m_Rifle == null || m_Chest == null) return;
            if (m_Rifle.parent != m_Chest)
                m_Rifle.SetParent(m_Chest, false);

            m_Rifle.localPosition = m_HolsterLocalPos;
            m_Rifle.localRotation = Quaternion.Euler(m_HolsterLocalEuler);
            m_Rifle.localScale = Vector3.one;
            m_IsHolstered = true;
        }

        private void AttachToRightHand()
        {
            if (m_Rifle == null || m_RightHand == null) return;
            if (m_Rifle.parent != m_RightHand)
                m_Rifle.SetParent(m_RightHand, false);

            m_Rifle.localPosition = m_HandLocalPos;
            m_Rifle.localRotation = Quaternion.Euler(m_HandLocalEuler);
            m_Rifle.localScale = Vector3.one;
            m_IsHolstered = false;
        }

        private void ApplyCombatPose(float weight)
        {
            if (weight <= 0.001f) return;

            Vector3 aimDir = ComputeClampedAimDirection();
            Vector3 aimRight = Vector3.Cross(Vector3.up, aimDir);
            if (aimRight.sqrMagnitude < 0.0001f) aimRight = transform.right;
            aimRight.Normalize();
            Vector3 aimUp = Vector3.Cross(aimDir, aimRight).normalized;

            if (m_Recoil > 0.001f)
            {
                aimDir = (aimDir + aimUp * (m_Recoil * 0.055f)).normalized;
                aimUp = Vector3.Cross(aimDir, aimRight).normalized;
            }

            // 1) Position right hand in front of right shoulder/chest with natural elbow bend.
            float kickBack = m_Recoil * 0.024f;
            Vector3 rightTarget = m_RightUpperArm.position
                + aimDir * (m_RightHandForwardOffset - kickBack)
                - aimUp * m_RightHandDownOffset
                - aimRight * m_RightHandInwardOffset;

            Vector3 rightPole = (aimRight * 0.68f - aimUp * 0.73f).normalized;
            SolveTwoBoneArm(m_RightUpperArm, m_RightLowerArm, m_RightHand, rightTarget, rightPole, weight);

            // Hand +X (knuckles) = aimDir, Hand +Y (back of hand) = aimRight, Hand +Z (thumb) = aimUp.
            Quaternion desiredRightHandRot = Quaternion.LookRotation(aimUp, aimRight);
            m_RightHand.rotation = Quaternion.Slerp(m_RightHand.rotation, desiredRightHandRot, weight);

            CurlRightFingers(weight);

            // 2) Bring left hand across to cradle the underbarrel foregrip.
            if (m_LeftUpperArm != null && m_LeftLowerArm != null && m_LeftHand != null && m_Rifle != null)
            {
                Vector3 foregripWorld = m_Rifle.TransformPoint(m_LeftHandForegripLocal);
                Vector3 leftPole = (-aimRight * 0.62f - aimUp * 0.78f).normalized;
                SolveTwoBoneArm(m_LeftUpperArm, m_LeftLowerArm, m_LeftHand, foregripWorld, leftPole, weight);

                // Left hand: +Z (thumb) = aimDir, +Y (back of hand) = -aimUp (so palm -Y cradles barrel), -X (fingers) = +aimRight.
                Quaternion desiredLeftHandRot = Quaternion.LookRotation(aimDir, -aimUp);
                m_LeftHand.rotation = Quaternion.Slerp(m_LeftHand.rotation, desiredLeftHandRot, weight);

                CurlLeftFingers(weight);
            }
        }

        private Vector3 ComputeClampedAimDirection()
        {
            Vector3 playerFwd = transform.forward;
            playerFwd.y = 0f;
            if (playerFwd.sqrMagnitude < 0.0001f) playerFwd = Vector3.forward;
            playerFwd.Normalize();

            Camera cam = Camera.main;
            if (cam == null || m_ForceAimPreview)
                return playerFwd;

            Vector3 camFwd = cam.transform.forward;
            Vector3 flatCam = new Vector3(camFwd.x, 0f, camFwd.z);
            if (flatCam.sqrMagnitude < 0.0001f) return playerFwd;
            flatCam.Normalize();

            float yaw = Mathf.Clamp(Vector3.SignedAngle(playerFwd, flatCam, Vector3.up), -55f, 55f);
            Vector3 clampedFlat = Quaternion.AngleAxis(yaw, Vector3.up) * playerFwd;

            float pitchDeg = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(camFwd.y, -0.95f, 0.95f)) * Mathf.Rad2Deg, -32f, 52f);
            Vector3 rightAxis = Vector3.Cross(Vector3.up, clampedFlat).normalized;
            return (Quaternion.AngleAxis(-pitchDeg, rightAxis) * clampedFlat).normalized;
        }

        private void CurlRightFingers(float weight)
        {
            // VRoid T-pose fingers are local identity; negative Z curls fingers cleanly into the palm (-Y).
            SetFingerCurl(m_RightFingerProximal, -42f, -72f, weight);
            SetFingerCurl(m_RightFingerIntermediate, -36f, -80f, weight);
            SetFingerCurl(m_RightFingerDistal, -28f, -55f, weight);

            if (m_RightThumbProximal != null)
            {
                Quaternion target = m_RightThumbProximal.localRotation * Quaternion.Euler(0f, 12f, -16f);
                m_RightThumbProximal.localRotation = Quaternion.Slerp(m_RightThumbProximal.localRotation, target, weight);
            }
            if (m_RightThumbIntermediate != null)
            {
                Quaternion target = Quaternion.Euler(0f, 0f, -24f);
                m_RightThumbIntermediate.localRotation = Quaternion.Slerp(m_RightThumbIntermediate.localRotation, target, weight);
            }
            if (m_RightThumbDistal != null)
            {
                Quaternion target = Quaternion.Euler(0f, 0f, -20f);
                m_RightThumbDistal.localRotation = Quaternion.Slerp(m_RightThumbDistal.localRotation, target, weight);
            }
        }

        private void CurlLeftFingers(float weight)
        {
            // VRoid left hand: -X = fingertips, -Y = palm -> positive Z curls fingers cleanly around underbarrel.
            SetFingerCurl(m_LeftFingerProximal, 32f, 38f, weight);
            SetFingerCurl(m_LeftFingerIntermediate, 34f, 40f, weight);
            SetFingerCurl(m_LeftFingerDistal, 24f, 30f, weight);
        }

        private static void SetFingerCurl(Transform[] bones, float indexAngle, float otherAngle, float weight)
        {
            if (bones == null) return;
            for (int i = 0; i < bones.Length; i++)
            {
                Transform b = bones[i];
                if (b == null) continue;
                float angle = (i == 0) ? indexAngle : otherAngle;
                Quaternion target = Quaternion.Euler(0f, 0f, angle);
                b.localRotation = Quaternion.Slerp(b.localRotation, target, weight);
            }
        }

        private static void SolveTwoBoneArm(
            Transform upper, Transform lower, Transform hand,
            Vector3 targetPos, Vector3 poleDir, float weight)
        {
            Vector3 pA = upper.position;
            Vector3 pB = lower.position;
            Vector3 pC = hand.position;

            float len1 = (pB - pA).magnitude;
            float len2 = (pC - pB).magnitude;
            if (len1 < 0.001f || len2 < 0.001f) return;

            Vector3 toTarget = targetPos - pA;
            float minDist = Mathf.Abs(len1 - len2) + 0.012f;
            float maxDist = (len1 + len2) - 0.008f;
            float dist = Mathf.Clamp(toTarget.magnitude, minDist, maxDist);
            Vector3 dir = toTarget.sqrMagnitude > 0.00001f ? toTarget.normalized : Vector3.forward;

            Vector3 bendDir = poleDir - dir * Vector3.Dot(poleDir, dir);
            if (bendDir.sqrMagnitude < 0.0001f) bendDir = Vector3.down;
            bendDir.Normalize();

            float cosAlpha = Mathf.Clamp((len1 * len1 + dist * dist - len2 * len2) / (2f * len1 * dist), -1f, 1f);
            float sinAlpha = Mathf.Sqrt(Mathf.Max(0f, 1f - cosAlpha * cosAlpha));

            Vector3 clampedTarget = pA + dir * dist;
            Vector3 elbowPos = pA + dir * (len1 * cosAlpha) + bendDir * (len1 * sinAlpha);

            AimBone(upper, lower, (elbowPos - pA).normalized, weight);
            AimBone(lower, hand, (clampedTarget - lower.position).normalized, weight);
        }

        private static void AimBone(Transform bone, Transform child, Vector3 desiredWorldDir, float weight)
        {
            Vector3 currentDir = child.position - bone.position;
            if (currentDir.sqrMagnitude < 0.00001f || desiredWorldDir.sqrMagnitude < 0.00001f) return;
            Quaternion delta = Quaternion.FromToRotation(currentDir.normalized, desiredWorldDir.normalized);
            bone.rotation = Quaternion.Slerp(bone.rotation, delta * bone.rotation, weight);
        }

        private static float Smoothstep01(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        private static Transform FindDeep(Transform parent, string targetName)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (c.name == targetName) return c;
                Transform found = FindDeep(c, targetName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
