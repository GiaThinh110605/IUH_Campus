using System.Linq;
using IUHCampus.Guardian.FestivalBooth;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IUHCampus.EditorTools
{
    /// <summary>
    /// Builds a colourful Festival Can-Knockdown booth ("FESTIVAL_BOOTH") next to the Festival Stage lawn,
    /// with a striped canopy, wooden counter, moving target platform, 3-2-1 can pyramid and ThrowSpot.
    /// </summary>
    public static class IUHFestivalBoothBuilder
    {
        public const string RootName = "FESTIVAL_BOOTH";
        private const string MaterialDir = "Assets/IUH_Campus/Materials/FestivalBooth";
        private static readonly Vector3 DefaultCentre = new Vector3(28f, 0f, -19f);

        [MenuItem("IUH/Campus/Add Festival Booth")]
        private static void MenuAdd()
        {
            var scene = SceneManager.GetActiveScene();
            var booth = Apply(scene);
            Selection.activeGameObject = booth;
            EditorSceneManager.MarkSceneDirty(scene);
        }

        [MenuItem("IUH/Campus/Rebuild Festival Booth")]
        private static void MenuRebuild()
        {
            var scene = SceneManager.GetActiveScene();
            var booth = Rebuild(scene);
            Selection.activeGameObject = booth;
            EditorSceneManager.MarkSceneDirty(scene);
        }

        public static GameObject Rebuild(Scene scene)
        {
            var existing = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            if (existing != null) Undo.DestroyObjectImmediate(existing);
            return Apply(scene);
        }

        public static GameObject Apply(Scene scene)
        {
            var existing = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            if (existing != null) return existing;

            var woodMat = Mat("M_Booth_Wood", new Color(0.55f, 0.34f, 0.18f));
            var redMat = Mat("M_Booth_Red", new Color(0.86f, 0.18f, 0.16f));
            var whiteMat = Mat("M_Booth_White", new Color(0.96f, 0.96f, 0.94f));
            var goldMat = Mat("M_Booth_Gold", new Color(0.95f, 0.75f, 0.20f));
            var canMat = Mat("M_Booth_Can", new Color(0.16f, 0.65f, 0.90f));
            var ballMat = Mat("M_Booth_Ball", new Color(0.95f, 0.42f, 0.12f));
            var spotMat = Mat("M_Booth_ThrowSpot", new Color(0.20f, 0.92f, 0.55f), new Color(0.20f, 0.92f, 0.55f) * 1.2f);

            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Festival Booth");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.position = DefaultCentre;

            // Floor pad
            Part(root, "FloorPad", PrimitiveType.Cube, new Vector3(0f, 0.03f, 0f), new Vector3(4.2f, 0.06f, 6.2f), woodMat, true);

            // Booth counter & back wall
            var table = Part(root, "Table", PrimitiveType.Cube, new Vector3(0f, 0.50f, 1.8f), new Vector3(3.4f, 0.95f, 1.1f), woodMat, true);
            Part(root, "BackWall", PrimitiveType.Cube, new Vector3(0f, 1.65f, 2.45f), new Vector3(3.6f, 3.2f, 0.14f), redMat, true);

            // Corner pillars & striped festival canopy
            Part(root, "Pillar_FL", PrimitiveType.Cylinder, new Vector3(-1.65f, 1.6f, 1.25f), new Vector3(0.14f, 1.6f, 0.14f), goldMat, true);
            Part(root, "Pillar_FR", PrimitiveType.Cylinder, new Vector3(1.65f, 1.6f, 1.25f), new Vector3(0.14f, 1.6f, 0.14f), goldMat, true);
            for (int i = 0; i < 5; i++)
            {
                float x = -1.44f + i * 0.72f;
                var stripeMat = i % 2 == 0 ? redMat : whiteMat;
                Part(root, $"Canopy_{i + 1}", PrimitiveType.Cube, new Vector3(x, 3.25f, 1.85f), new Vector3(0.72f, 0.14f, 1.5f), stripeMat, false);
            }

            // Moving target platform + 6 cans (3-2-1)
            var platform = Part(root, "TargetPlatform", PrimitiveType.Cube, new Vector3(0f, 1.02f, 1.8f), new Vector3(1.1f, 0.08f, 0.65f), goldMat, true);
            Vector3[] canOffsets =
            {
                new Vector3(-0.24f, 0.16f, 0f),
                new Vector3(0f, 0.16f, 0f),
                new Vector3(0.24f, 0.16f, 0f),
                new Vector3(-0.12f, 0.42f, 0f),
                new Vector3(0.12f, 0.42f, 0f),
                new Vector3(0f, 0.68f, 0f)
            };
            for (int i = 0; i < canOffsets.Length; i++)
            {
                var can = Part(platform, $"Can_{i + 1}", PrimitiveType.Cylinder, canOffsets[i], new Vector3(0.16f, 0.12f, 0.16f), canMat, true);
                var rb = can.AddComponent<Rigidbody>();
                rb.mass = 0.25f;
            }

            // Throw spot + luminous festival sign beacon
            var spot = Part(root, "ThrowSpot", PrimitiveType.Cylinder, new Vector3(0f, 0.065f, -2.2f), new Vector3(2.2f, 0.01f, 2.2f), spotMat, false);
            Part(root, "FestivalBeacon", PrimitiveType.Sphere, new Vector3(0f, 4.1f, 1.85f), new Vector3(0.55f, 0.55f, 0.55f), spotMat, false);

            var booth = root.AddComponent<IUHFestivalBooth>();
            var so = new SerializedObject(booth);
            so.FindProperty("m_ThrowSpot").objectReferenceValue = spot.transform;
            so.FindProperty("m_Table").objectReferenceValue = table.transform;
            so.FindProperty("m_TargetPlatform").objectReferenceValue = platform.transform;
            so.FindProperty("m_BallMaterial").objectReferenceValue = ballMat;
            so.FindProperty("m_CanMaterial").objectReferenceValue = canMat;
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
