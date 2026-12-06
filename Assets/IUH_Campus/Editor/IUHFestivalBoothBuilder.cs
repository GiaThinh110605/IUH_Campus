using System.Linq;
using IUHCampus.Guardian.FestivalBooth;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IUHCampus.EditorTools
{
    /// <summary>
    /// Builds the Festival Claw Machine ("FESTIVAL_BOOTH") next to the Campus Festival stage.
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

            var pinkMat = Mat("M_Booth_Red", new Color(0.92f, 0.20f, 0.45f));
            var whiteMat = Mat("M_Booth_White", new Color(0.96f, 0.96f, 0.98f));
            var goldMat = Mat("M_Booth_Gold", new Color(0.95f, 0.78f, 0.22f));
            var darkMat = Mat("M_Booth_Wood", new Color(0.14f, 0.16f, 0.22f));
            var chromeMat = Mat("M_Booth_Chrome", new Color(0.82f, 0.85f, 0.90f));
            var neonMat = Mat("M_Booth_Neon", new Color(1.0f, 0.88f, 0.28f), new Color(1.0f, 0.82f, 0.20f) * 1.6f);
            var glassMat = GlassMat("M_Booth_Glass", new Color(0.78f, 0.92f, 1.0f, 0.16f));
            var spotMat = Mat("M_Booth_ThrowSpot", new Color(0.20f, 0.92f, 0.55f), new Color(0.20f, 0.92f, 0.55f) * 1.2f);

            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Festival Claw Machine");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.position = DefaultCentre;

            // Arcade cabinet base, coin slot, prize chute & control deck
            Part(root, "Base", PrimitiveType.Cube, new Vector3(0f, 0.45f, 0.6f), new Vector3(2.4f, 0.90f, 1.9f), pinkMat, true);
            Part(root, "BaseTrim", PrimitiveType.Cube, new Vector3(0f, 0.91f, 0.6f), new Vector3(2.46f, 0.06f, 1.96f), goldMat, false);
            Part(root, "FloorBed", PrimitiveType.Cube, new Vector3(0f, 0.95f, 0.6f), new Vector3(2.1f, 0.06f, 1.6f), darkMat, true);

            // Control panel sticking out in front
            var deck = Part(root, "ControlDeck", PrimitiveType.Cube, new Vector3(0f, 0.84f, -0.46f), new Vector3(1.85f, 0.14f, 0.36f), darkMat, false);
            deck.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            Part(deck, "JoystickBase", PrimitiveType.Cylinder, new Vector3(-0.22f, 0.52f, 0f), new Vector3(0.08f, 0.08f, 0.14f), chromeMat, false);
            Part(deck, "JoystickStem", PrimitiveType.Cylinder, new Vector3(-0.22f, 1.10f, 0f), new Vector3(0.022f, 0.55f, 0.05f), chromeMat, false);
            Part(deck, "JoystickBall", PrimitiveType.Sphere, new Vector3(-0.22f, 1.75f, 0f), new Vector3(0.07f, 0.55f, 0.28f), pinkMat, false);
            Part(deck, "GrabButton", PrimitiveType.Cylinder, new Vector3(0.18f, 0.58f, 0f), new Vector3(0.09f, 0.18f, 0.24f), neonMat, false);

            // Prize chute & coin slot on front face
            Part(root, "PrizeChuteFrame", PrimitiveType.Cube, new Vector3(-0.62f, 0.36f, -0.36f), new Vector3(0.62f, 0.48f, 0.12f), darkMat, false);
            Part(root, "PrizeChuteFlap", PrimitiveType.Cube, new Vector3(-0.62f, 0.36f, -0.41f), new Vector3(0.50f, 0.36f, 0.04f), glassMat, false);
            Part(root, "CoinSlot", PrimitiveType.Cube, new Vector3(0.45f, 0.46f, -0.37f), new Vector3(0.24f, 0.32f, 0.06f), chromeMat, false);

            // Pillars, back wall & transparent glass enclosure
            Part(root, "Pillar_FL", PrimitiveType.Cube, new Vector3(-1.12f, 1.85f, -0.28f), new Vector3(0.14f, 1.9f, 0.14f), goldMat, true);
            Part(root, "Pillar_FR", PrimitiveType.Cube, new Vector3(1.12f, 1.85f, -0.28f), new Vector3(0.14f, 1.9f, 0.14f), goldMat, true);
            Part(root, "Pillar_BL", PrimitiveType.Cube, new Vector3(-1.12f, 1.85f, 1.48f), new Vector3(0.14f, 1.9f, 0.14f), goldMat, true);
            Part(root, "Pillar_BR", PrimitiveType.Cube, new Vector3(1.12f, 1.85f, 1.48f), new Vector3(0.14f, 1.9f, 0.14f), goldMat, true);
            Part(root, "BackPanel", PrimitiveType.Cube, new Vector3(0f, 1.85f, 1.50f), new Vector3(2.2f, 1.9f, 0.10f), whiteMat, true);

            Part(root, "Glass_Front", PrimitiveType.Cube, new Vector3(0f, 1.85f, -0.28f), new Vector3(2.10f, 1.80f, 0.025f), glassMat, false);
            Part(root, "Glass_Left", PrimitiveType.Cube, new Vector3(-1.12f, 1.85f, 0.60f), new Vector3(0.025f, 1.80f, 1.62f), glassMat, false);
            Part(root, "Glass_Right", PrimitiveType.Cube, new Vector3(1.12f, 1.85f, 0.60f), new Vector3(0.025f, 1.80f, 1.62f), glassMat, false);

            // Top canopy & neon marquee
            Part(root, "TopCanopy", PrimitiveType.Cube, new Vector3(0f, 2.88f, 0.6f), new Vector3(2.5f, 0.30f, 2.0f), pinkMat, true);
            Part(root, "MarqueeFront", PrimitiveType.Cube, new Vector3(0f, 2.90f, -0.42f), new Vector3(2.15f, 0.24f, 0.06f), neonMat, false);

            // Cabinet interior anchor, overhead gantry rail & 3-prong claw head
            var interior = new GameObject("CabinetInterior");
            interior.transform.SetParent(root.transform, false);
            interior.transform.localPosition = new Vector3(0f, 0f, 0.6f);

            Part(interior, "GantryRail_Back", PrimitiveType.Cube, new Vector3(0f, 2.66f, 0.78f), new Vector3(2.0f, 0.06f, 0.06f), chromeMat, false);
            Part(interior, "GantryRail_Front", PrimitiveType.Cube, new Vector3(0f, 2.66f, -0.78f), new Vector3(2.0f, 0.06f, 0.06f), chromeMat, false);

            var clawHead = Part(interior, "ClawHead", PrimitiveType.Cylinder, new Vector3(0f, 2.15f, 0f), new Vector3(0.18f, 0.14f, 0.18f), goldMat, false);
            Part(clawHead, "Cable", PrimitiveType.Cylinder, new Vector3(0f, 2.2f, 0f), new Vector3(0.18f, 1.8f, 0.18f), chromeMat, false);
            var p1 = Part(clawHead, "Prong_1", PrimitiveType.Cube, new Vector3(-0.18f, -0.95f, 0f), new Vector3(0.16f, 1.3f, 0.16f), chromeMat, false);
            p1.transform.localRotation = Quaternion.Euler(0f, 0f, -20f);
            var p2 = Part(clawHead, "Prong_2", PrimitiveType.Cube, new Vector3(0.18f, -0.95f, 0f), new Vector3(0.16f, 1.3f, 0.16f), chromeMat, false);
            p2.transform.localRotation = Quaternion.Euler(0f, 0f, 20f);
            var p3 = Part(clawHead, "Prong_3", PrimitiveType.Cube, new Vector3(0f, -0.95f, 0.18f), new Vector3(0.16f, 1.3f, 0.16f), chromeMat, false);
            p3.transform.localRotation = Quaternion.Euler(-20f, 0f, 0f);

            var spot = Part(root, "ThrowSpot", PrimitiveType.Cylinder, new Vector3(0f, 0.065f, -1.6f), new Vector3(2.2f, 0.01f, 2.2f), spotMat, false);
            Part(root, "FestivalBeacon", PrimitiveType.Sphere, new Vector3(0f, 3.65f, 0.6f), new Vector3(0.65f, 0.65f, 0.65f), spotMat, false);

            var booth = root.AddComponent<IUHFestivalBooth>();
            var so = new SerializedObject(booth);
            so.FindProperty("m_ThrowSpot").objectReferenceValue = spot.transform;
            so.FindProperty("m_CabinetInterior").objectReferenceValue = interior.transform;
            so.FindProperty("m_ClawHead").objectReferenceValue = clawHead.transform;

            var importedToys = FindImportedClawOrToyPrefabs();
            if (importedToys.Length > 0)
            {
                var arrProp = so.FindProperty("m_PlushiePrefabs");
                arrProp.arraySize = importedToys.Length;
                for (int i = 0; i < importedToys.Length; i++)
                {
                    arrProp.GetArrayElementAtIndex(i).objectReferenceValue = importedToys[i];
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            return root;
        }

        private static GameObject[] FindImportedClawOrToyPrefabs()
        {
            var guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
            var list = new System.Collections.Generic.List<GameObject>();
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string lower = path.ToLowerInvariant();
                if (lower.Contains("low-poly wooden kid") || lower.Contains("claw machine") || lower.Contains("clawmachine") || lower.Contains("ithappy") || lower.Contains("keysmash") || lower.Contains("plush"))
                {
                    if (lower.Contains("demo") || lower.Contains("scene") || lower.Contains("camera")) continue;
                    var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (go != null && go.GetComponentInChildren<Renderer>(true) != null)
                    {
                        list.Add(go);
                    }
                }
            }
            return list.ToArray();
        }

        private static Material GlassMat(string name, Color albedo)
        {
            EnsureDir(MaterialDir);
            string path = $"{MaterialDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", albedo);
            mat.color = albedo;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.92f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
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
