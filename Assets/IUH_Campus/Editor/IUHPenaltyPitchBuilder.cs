using System.Linq;
using IUHCampus.Guardian.PenaltyKick;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IUHCampus.EditorTools
{
    public static class IUHPenaltyPitchBuilder
    {
        public const string RootName = "PENALTY_PITCH";
        private const string MaterialDir = "Assets/IUH_Campus/Materials/PenaltyKick";
        private static readonly Vector3 DefaultCentre = new Vector3(-48f, 0f, -30f);

        [MenuItem("IUH/Campus/Add Penalty Pitch")]
        private static void MenuAdd()
        {
            var scene = SceneManager.GetActiveScene();
            var go = Apply(scene);
            Selection.activeGameObject = go;
            EditorSceneManager.MarkSceneDirty(scene);
        }

        [MenuItem("IUH/Campus/Rebuild Penalty Pitch")]
        private static void MenuRebuild()
        {
            var scene = SceneManager.GetActiveScene();
            var existing = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            if (existing != null) Undo.DestroyObjectImmediate(existing);
            var go = Apply(scene);
            Selection.activeGameObject = go;
            EditorSceneManager.MarkSceneDirty(scene);
        }

        public static GameObject Apply(Scene scene)
        {
            var existing = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            if (existing != null) return existing;

            var turfMat = Mat("M_Penalty_Turf", new Color(0.14f, 0.56f, 0.24f));
            var lineMat = Mat("M_Penalty_Line", new Color(0.96f, 0.96f, 0.94f));
            var postMat = Mat("M_Penalty_Post", new Color(0.95f, 0.96f, 0.98f));
            var keeperMat = Mat("M_Penalty_Keeper", new Color(0.16f, 0.62f, 0.95f), new Color(0.16f, 0.62f, 0.95f) * 0.5f);
            var ballMat = Mat("M_Penalty_Ball", new Color(0.96f, 0.96f, 0.96f));
            var spotMat = Mat("M_Penalty_Spot", new Color(0.20f, 0.92f, 0.45f), new Color(0.20f, 0.92f, 0.45f) * 1.1f);

            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Penalty Pitch");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.position = DefaultCentre;

            // Turf + lines
            Part(root, "Turf", PrimitiveType.Cube, new Vector3(0f, 0.03f, 0f), new Vector3(8.5f, 0.06f, 11.5f), turfMat, true);
            Part(root, "Line_Goal", PrimitiveType.Cube, new Vector3(0f, 0.065f, 4.6f), new Vector3(8.0f, 0.005f, 0.08f), lineMat, false);
            Part(root, "Line_Box", PrimitiveType.Cube, new Vector3(0f, 0.065f, 1.5f), new Vector3(6.2f, 0.005f, 0.08f), lineMat, false);

            // Goalposts & crossbar
            Part(root, "Post_L", PrimitiveType.Cylinder, new Vector3(-2.15f, 1.15f, 4.6f), new Vector3(0.14f, 1.15f, 0.14f), postMat, true);
            Part(root, "Post_R", PrimitiveType.Cylinder, new Vector3(2.15f, 1.15f, 4.6f), new Vector3(0.14f, 1.15f, 0.14f), postMat, true);
            Part(root, "Crossbar", PrimitiveType.Cylinder, new Vector3(0f, 2.30f, 4.6f), new Vector3(0.14f, 2.22f, 0.14f), postMat, true)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            var goalCenter = new GameObject("GoalCenter");
            goalCenter.transform.SetParent(root.transform, false);
            goalCenter.transform.localPosition = new Vector3(0f, 0.06f, 4.6f);

            // Mech Goalkeeper (George.fbx from Quaternius Animated Mech Pack, fallback to Capsule)
            GameObject keeper;
            var mechPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/IUH_Campus/ThirdParty/Quaternius/AnimatedMech/George.fbx");
            if (mechPrefab != null)
            {
                keeper = (GameObject)PrefabUtility.InstantiatePrefab(mechPrefab);
                keeper.name = "Goalkeeper";
                keeper.transform.SetParent(root.transform, false);
                keeper.transform.localPosition = new Vector3(0f, 0.06f, 4.25f);
                keeper.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                keeper.transform.localScale = Vector3.one * 0.45f;
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/IUH_Campus/ThirdParty/Quaternius/AnimatedMech/George_Texture.png");
                if (tex != null)
                {
                    var mechMat = Mat("M_Penalty_Mech", Color.white);
                    mechMat.mainTexture = tex;
                    foreach (var r in keeper.GetComponentsInChildren<Renderer>(true))
                    {
                        r.sharedMaterial = mechMat;
                    }
                }
            }
            else
            {
                keeper = Part(root, "Goalkeeper", PrimitiveType.Capsule, new Vector3(0f, 0.95f, 4.25f), new Vector3(0.65f, 0.85f, 0.45f), keeperMat, false);
            }

            // Penalty spot + luminous beacon above crossbar
            var spot = Part(root, "PenaltySpot", PrimitiveType.Cylinder, new Vector3(0f, 0.065f, -3.2f), new Vector3(2.2f, 0.01f, 2.2f), spotMat, false);
            Part(root, "PenaltyBeacon", PrimitiveType.Sphere, new Vector3(0f, 4.2f, 4.6f), new Vector3(0.85f, 0.85f, 0.85f), spotMat, false);

            var pitch = root.AddComponent<IUHPenaltyPitch>();
            var so = new SerializedObject(pitch);
            so.FindProperty("m_PenaltySpot").objectReferenceValue = spot.transform;
            so.FindProperty("m_GoalCenter").objectReferenceValue = goalCenter.transform;
            so.FindProperty("m_Goalkeeper").objectReferenceValue = keeper.transform;
            so.FindProperty("m_BallMaterial").objectReferenceValue = ballMat;
            so.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        private static GameObject Part(GameObject parent, string name, PrimitiveType primitive,
            Vector3 localPos, Vector3 scale, Material mat, bool collider)
        {
            var go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            if (!collider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            return go;
        }

        private static Material Mat(string name, Color albedo, Color? emission = null)
        {
            EnsureDir(MaterialDir);
            string path = $"{MaterialDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader) { color = albedo };
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void EnsureDir(string dir)
        {
            if (AssetDatabase.IsValidFolder(dir)) return;
            var parts = dir.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
