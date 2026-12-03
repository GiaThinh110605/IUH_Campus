using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IUHCampus.EditorTools
{
    public static class IUHDemoPolishTool
    {
        const string ScenePath = "Assets/IUH_Campus/Scenes/IUH_SharedCampus_Concept.unity";
        const string FixedWallMeshPath = "Assets/IUH_Campus/Meshes/PerimeterWall_Fixed.asset";
        const string WarmGraniteMatPath = "Assets/IUH_Campus/SharedCampusConcept/Materials/Warm granite.mat";
        const string EvidenceDir = "C:/Users/Admin/.gemini/antigravity/brain/b17556c4-96ff-481a-9734-ac6a314787e1";

        [MenuItem("IUH/Campus/Apply Demo Polish")]
        public static void ApplyAndInspect()
        {
            var sb = new StringBuilder();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // 1. Hide Hot Air Balloon and Companion Drone temporarily
            HideObject(scene, "IUH_HOT_AIR_BALLOON", sb);
            HideObject(scene, "IUH_GUARDIAN_DRONE", sb);

            // 2. Fix inverted winding/normals on Perimeter wall so West & East caps match lighting 100%
            FixPerimeterWallLighting(sb);

            // 3. Polish Canteen Seating (Poly Pizza): align stools/tables/umbrellas cleanly & apply bright URP Lit materials
            PolishCanteenSeating(sb);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            // 4. Snap verification photos (West wall, East wall, Canteen overview)
            Snap("demo_wall_west.png", new Vector3(-51.0f, 3.0f, 15.5f), new Vector3(-56.0f, 1.3f, 19.5f));
            Snap("demo_wall_east.png", new Vector3(51.0f, 3.0f, 9.5f), new Vector3(56.0f, 1.3f, 13.3f));

            var canteen = GameObject.Find("Canteen terrace_9") ?? GameObject.Find("Canteen_8");
            if (canteen != null)
            {
                var b = GetHierarchyBounds(canteen);
                Snap("demo_canteen_after.png", new Vector3(-24f, 6.2f, -31.5f), new Vector3(-34f, 1.0f, -21.5f));
                sb.AppendLine($"Canteen bounds: center={b.center:F2} size={b.size:F2}");
            }

            File.WriteAllText(Path.Combine(EvidenceDir, "demo_polish_report.txt"), sb.ToString());
            Debug.Log("[IUHDemoPolishTool]\n" + sb);
        }

        static void HideObject(Scene scene, string objName, StringBuilder sb)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var target = root.name == objName ? root.transform : FindDeep(root.transform, objName);
                if (target != null)
                {
                    target.gameObject.SetActive(false);
                    sb.AppendLine($"Hidden {objName} (pos={target.position:F2})");
                    return;
                }
            }
            sb.AppendLine($"NOT FOUND: {objName}");
        }

        static Transform FindDeep(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                var c = parent.GetChild(i);
                if (c.name == name) return c;
                var found = FindDeep(c, name);
                if (found != null) return found;
            }
            return null;
        }

        static void FixPerimeterWallLighting(StringBuilder sb)
        {
            var fence = GameObject.Find("CAMPUS_PERIMETER_FENCE");
            if (fence == null) { sb.AppendLine("No CAMPUS_PERIMETER_FENCE"); return; }

            var pw = fence.transform.Find("Perimeter wall");
            if (pw == null) { sb.AppendLine("No Perimeter wall"); return; }

            var mf = pw.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                var src = mf.sharedMesh;
                bool inverted = IsMeshInverted(pw, src);
                sb.AppendLine($"Perimeter wall mesh='{src.name}' inverted={inverted}");

                if (inverted)
                {
                    var fixedMesh = Object.Instantiate(src);
                    fixedMesh.name = "PerimeterWall_Fixed";
                    for (int s = 0; s < fixedMesh.subMeshCount; s++)
                    {
                        var tris = fixedMesh.GetTriangles(s);
                        for (int i = 0; i < tris.Length; i += 3)
                        {
                            int tmp = tris[i + 1];
                            tris[i + 1] = tris[i + 2];
                            tris[i + 2] = tmp;
                        }
                        fixedMesh.SetTriangles(tris, s);
                    }
                    fixedMesh.RecalculateNormals();
                    fixedMesh.RecalculateTangents();
                    fixedMesh.RecalculateBounds();

                    if (!AssetDatabase.IsValidFolder("Assets/IUH_Campus/Meshes"))
                        AssetDatabase.CreateFolder("Assets/IUH_Campus", "Meshes");
                    var existing = AssetDatabase.LoadAssetAtPath<Mesh>(FixedWallMeshPath);
                    if (existing != null) AssetDatabase.DeleteAsset(FixedWallMeshPath);
                    AssetDatabase.CreateAsset(fixedMesh, FixedWallMeshPath);
                    mf.sharedMesh = fixedMesh;
                    sb.AppendLine("Created and assigned " + FixedWallMeshPath);
                }
            }

            var warmGranite = AssetDatabase.LoadAssetAtPath<Material>(WarmGraniteMatPath);
            if (warmGranite != null)
            {
                SetMat(pw, warmGranite);
                SetMat(fence.transform.Find("PerimeterWall_WestCap"), warmGranite);
                SetMat(fence.transform.Find("PerimeterWall_EastCap"), warmGranite);
                sb.AppendLine("Assigned Warm granite.mat to Perimeter wall + WestCap + EastCap");
            }
        }

        static bool IsMeshInverted(Transform t, Mesh m)
        {
            var verts = m.vertices;
            var tris = m.triangles;
            for (int i = 0; i < tris.Length; i += 3)
            {
                var a = t.TransformPoint(verts[tris[i]]);
                var b = t.TransformPoint(verts[tris[i + 1]]);
                var c = t.TransformPoint(verts[tris[i + 2]]);
                var mid = (a + b + c) / 3f;
                if (mid.x < -55f && mid.z > 18.75f && mid.y > 0.2f && mid.y < 0.9f)
                {
                    var n = Vector3.Cross(b - a, c - a).normalized;
                    return n.z < 0f;
                }
            }
            return false;
        }

        static void SetMat(Transform t, Material mat)
        {
            if (t == null) return;
            var r = t.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }

        static void PolishCanteenSeating(StringBuilder sb)
        {
            var seating = GameObject.Find("Seating (Poly Pizza)");
            if (seating == null) { sb.AppendLine("Seating (Poly Pizza) NOT FOUND"); return; }

            var woodLight = MakeLitMat("M_Canteen_WoodLight", new Color(.74f, .49f, .28f), .28f);
            var woodDark  = MakeLitMat("M_Canteen_WoodDark",  new Color(.48f, .30f, .16f), .24f);
            var umbBlue   = MakeLitMat("M_Canteen_UmbrellaBlue",  new Color(.14f, .38f, .76f), .20f);
            var umbCream  = MakeLitMat("M_Canteen_UmbrellaCream", new Color(.94f, .91f, .83f), .22f);

            // Cleanly align all 3 dining sets at z = -22.20 (1.1 m clear of Canteen awning at z = -19.08)
            // with 6 stools neatly spaced on both sides (z = -23.25 and z = -21.15), none clipping into tables.
            float[] tableXs = { -43.5f, -33.0f, -22.5f };
            const float floorY = 0.24f;
            const float tableZ = -22.20f;
            float[] stoolDx = { -0.85f, 0f, 0.85f };

            for (int t = 0; t < 3; t++)
            {
                int idx = t + 1;
                float tx = tableXs[t];

                var table = seating.transform.Find("Table_" + idx);
                if (table != null)
                {
                    table.position = new Vector3(tx, floorY, tableZ);
                    ApplyWoodMaterials(table.gameObject, woodLight, woodDark);
                }

                var umb = seating.transform.Find("Umbrella_" + idx);
                if (umb != null)
                {
                    umb.position = new Vector3(tx, floorY, tableZ);
                    ApplyUmbrellaMaterials(umb.gameObject, umbCream, umbBlue);
                }

                for (int s = 0; s < 6; s++)
                {
                    var stool = seating.transform.Find($"Stool_{idx}_{s + 1}");
                    if (stool == null) continue;
                    float sz = s < 3 ? tableZ - 1.05f : tableZ + 1.05f;
                    float sx = tx + stoolDx[s % 3];
                    stool.position = new Vector3(sx, floorY, sz);
                    ApplyWoodMaterials(stool.gameObject, woodLight, woodDark);
                }
            }
            sb.AppendLine("Aligned 3 Canteen seating sets (z=-22.20, 6 stools each) and applied bright URP Lit materials.");
        }

        static void ApplyWoodMaterials(GameObject go, Material lightMat, Material darkMat)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string n = mats[i] != null ? mats[i].name.ToLower() : "";
                    mats[i] = n.Contains("dark") ? darkMat : (i == 0 ? lightMat : darkMat);
                }
                r.sharedMaterials = mats;
            }
        }

        static void ApplyUmbrellaMaterials(GameObject go, Material creamMat, Material blueMat)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string n = mats[i] != null ? mats[i].name : "";
                    // In Poly by Google Umbrella: Mat.1 is the pole/rib cream, Mat is the blue canopy
                    mats[i] = n.Contains(".1") || i == 0 ? creamMat : blueMat;
                }
                r.sharedMaterials = mats;
            }
        }

        static Material MakeLitMat(string name, Color color, float smoothness)
        {
            const string dir = "Assets/IUH_Campus/Materials/Canteen";
            if (!AssetDatabase.IsValidFolder(dir))
                AssetDatabase.CreateFolder("Assets/IUH_Campus/Materials", "Canteen");
            string path = $"{dir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Bounds GetHierarchyBounds(GameObject go)
        {
            var rends = go.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            return b;
        }

        static void Snap(string fname, Vector3 pos, Vector3 lookAt)
        {
            var camGo = new GameObject("_SnapCam");
            var cam = camGo.AddComponent<Camera>();
            cam.transform.position = pos;
            cam.transform.LookAt(lookAt);
            cam.fieldOfView = 52f;
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(EvidenceDir, fname), tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camGo);
        }
    }
}

