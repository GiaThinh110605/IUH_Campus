using System.Linq;
using IUHCampus.Guardian.FountainFishing;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IUHCampus.EditorTools
{
    public static class IUHFountainFishingBuilder
    {
        public const string RootName = "FOUNTAIN_FISHING";
        private const string MaterialDir = "Assets/IUH_Campus/Materials/FountainFishing";
        private static readonly Vector3 DefaultCentre = new Vector3(7.2f, 0.12f, 10.0f);

        [MenuItem("IUH/Campus/Add Fountain Fishing")]
        private static void MenuAdd()
        {
            var scene = SceneManager.GetActiveScene();
            var go = Apply(scene);
            Selection.activeGameObject = go;
            EditorSceneManager.MarkSceneDirty(scene);
        }

        [MenuItem("IUH/Campus/Rebuild Fountain Fishing")]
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

            var woodMat = Mat("M_Fishing_Wood", new Color(0.52f, 0.34f, 0.18f));
            var spotMat = Mat("M_Fishing_Spot", new Color(0.16f, 0.78f, 0.96f), new Color(0.16f, 0.78f, 0.96f) * 1.1f);
            var bucketMat = Mat("M_Fishing_Bucket", new Color(0.92f, 0.56f, 0.14f));

            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Fountain Fishing");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.position = DefaultCentre;

            var spot = Part(root, "FishingSpot", PrimitiveType.Cylinder, Vector3.zero, new Vector3(2.2f, 0.02f, 2.2f), spotMat, false);
            Part(root, "DockPad", PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), new Vector3(1.8f, 0.04f, 1.4f), woodMat, true);
            Part(root, "Bucket", PrimitiveType.Cylinder, new Vector3(0.65f, 0.22f, -0.35f), new Vector3(0.32f, 0.20f, 0.32f), bucketMat, true);
            Part(root, "SignPost", PrimitiveType.Cylinder, new Vector3(0.85f, 1.4f, 0.65f), new Vector3(0.10f, 1.4f, 0.10f), woodMat, true);
            Part(root, "BeaconOrb", PrimitiveType.Sphere, new Vector3(0.85f, 2.95f, 0.65f), new Vector3(0.45f, 0.45f, 0.45f), spotMat, false);

            var waterTarget = new GameObject("WaterTarget");
            waterTarget.transform.SetParent(root.transform, false);
            waterTarget.transform.position = new Vector3(0f, 0.65f, 10.0f);

            var comp = root.AddComponent<IUHFountainFishing>();
            var so = new SerializedObject(comp);
            so.FindProperty("m_FishingSpot").objectReferenceValue = spot.transform;
            so.FindProperty("m_WaterTarget").objectReferenceValue = waterTarget.transform;
            so.FindProperty("m_FountainRingMode").boolValue = true;
            const string fishDir = "Assets/IUH_Campus/ThirdParty/Quaternius/CuteFish";
            so.FindProperty("m_RodPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{fishDir}/FishingRod_Lvl3.fbx");
            so.FindProperty("m_LurePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{fishDir}/Lure_1.fbx");
            string[] fishNames = { "Koi.fbx", "Goldfish.fbx", "BlueTang.fbx", "Clownfish.fbx", "Betta.fbx", "Puffer.fbx" };
            var fishProp = so.FindProperty("m_FishPrefabs");
            fishProp.arraySize = fishNames.Length;
            for (int i = 0; i < fishNames.Length; i++)
            {
                fishProp.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{fishDir}/{fishNames[i]}");
            }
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
