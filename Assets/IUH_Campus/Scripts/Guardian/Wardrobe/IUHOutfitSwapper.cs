using System.Collections.Generic;
using UnityEngine;

namespace IUHCampus.Guardian.Wardrobe
{
    /// <summary>
    /// Swaps the VRoid model under the player root (skeleton "Root", meshes, "secondary" spring bones) for the one in
    /// an outfit prefab. The Animator, Humanoid and Vrm10Instance stay on the root (the controller uses them), so their
    /// data is copied from the outfit and pointed at the moved objects. Other children (camera root, wings, HUD) stay.
    /// </summary>
    public static class IUHOutfitSwapper
    {
        public static void Apply(GameObject player, GameObject outfitPrefab)
        {
            if (player == null || outfitPrefab == null) return;
            Transform root = player.transform;

            // Instantiate under an inactive holder so nothing in the copy wakes up.
            var holder = new GameObject("OutfitHolder");
            holder.SetActive(false);
            var copy = Object.Instantiate(outfitPrefab, holder.transform, false);

            var visualNames = new HashSet<string>();
            foreach (Transform child in copy.transform) visualNames.Add(child.name);

            // Preserve equipped hand weapon across outfit swaps so changing clothes never deletes the blaster.
            Transform weapon = FindDeep(root, "IUH_CYBER_PLASMA_RIFLE");
            Vector3 weaponLocalPos = Vector3.zero;
            Quaternion weaponLocalRot = Quaternion.identity;
            Vector3 weaponLocalScale = Vector3.one;
            if (weapon != null)
            {
                weaponLocalPos = weapon.localPosition;
                weaponLocalRot = weapon.localRotation;
                weaponLocalScale = weapon.localScale;
                weapon.SetParent(root, false);
            }

            // Vrm10Instance caches the old skeleton privately, so it is replaced, not reused (one per object).
            var oldVrm = player.GetComponent<UniVRM10.Vrm10Instance>();
            bool hadVrm = oldVrm != null;
            if (hadVrm) Object.DestroyImmediate(oldVrm);

            // Detach before destroying so this frame's lookups only see the new model.
            var old = new List<Transform>();
            foreach (Transform child in root) if (visualNames.Contains(child.name)) old.Add(child);
            int sibling = old.Count > 0 ? old[0].GetSiblingIndex() : root.childCount;
            foreach (var t in old) { t.SetParent(null, false); Object.Destroy(t.gameObject); }

            var moved = new List<Transform>();
            foreach (Transform child in copy.transform) moved.Add(child);
            foreach (var t in moved)
            {
                t.SetParent(root, false);
                t.SetSiblingIndex(sibling++);
            }

            CopyData(copy.GetComponent<UniHumanoid.Humanoid>(), player.GetComponent<UniHumanoid.Humanoid>());
            if (hadVrm) CopyData(copy.GetComponent<UniVRM10.Vrm10Instance>(), player.AddComponent<UniVRM10.Vrm10Instance>());

            var animator = player.GetComponent<Animator>();
            var source = copy.GetComponent<Animator>();
            if (animator != null && source != null)
            {
                animator.avatar = source.avatar;
                animator.Rebind();
            }

            if (weapon != null)
            {
                Transform newRightHand = animator != null ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
                if (newRightHand == null) newRightHand = FindDeep(root, "J_Bip_R_Hand");
                if (newRightHand != null)
                {
                    weapon.SetParent(newRightHand, false);
                    weapon.localPosition = weaponLocalPos;
                    weapon.localRotation = weaponLocalRot;
                    weapon.localScale = weaponLocalScale;
                }
            }
            Object.Destroy(holder);

            var grounder = player.GetComponent<Visual.IUHVisualFeetGrounder>();
            if (grounder != null) grounder.Reinitialize();

            var blasterPose = player.GetComponent<IUHCampus.Combat.IUHBlasterHandPose>();
            if (blasterPose != null) blasterPose.RebindSkeleton();

            Visual.IUHMobileCharacterMaterialFallback.Apply(player);
        }

        // References inside the copy point at the moved objects, so a JSON round trip re-targets them.
        static void CopyData(Component from, Component to)
        {
            if (from == null || to == null) return;
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(from), to);
        }

        static Transform FindDeep(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (c.name == name) return c;
                Transform found = FindDeep(c, name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
