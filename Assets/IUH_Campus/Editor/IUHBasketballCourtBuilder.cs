using System.Linq;
using IUHCampus.Guardian.Basketball;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IUHCampus.EditorTools
{
    /// <summary>
    /// Builds the small one-hoop basketball court in the sports corner (centre (34, 0, 26), 8 x 10 m, hoop at the
    /// north end) from primitives, with its IUHBasketballCourt. Running it again returns the existing court.
    /// </summary>
    public static class IUHBasketballCourtBuilder
    {
        public const string RootName = "BASKETBALL_COURT";
        const string MaterialDir = "Assets/IUH_Campus/Materials/Basketball";
        static readonly Vector3 Centre = new Vector3(34f, 0f, 26f);
        const float Width = 8f, Length = 10f, RimHeight = 3.05f, ThrowDistance = 4.5f;
        // The sports-corner paving is 0.045-0.05 m high (visual only); the court sits just above it.
        const float FloorTop = .07f;

        [MenuItem("IUH/Campus/Add Basketball Court")]
        static void Menu()
        {
            var scene = SceneManager.GetActiveScene();
            var court = Apply(scene);
            Selection.activeGameObject = court;
            EditorSceneManager.MarkSceneDirty(scene);
        }

        public static GameObject Apply(Scene scene)
        {
            var existing = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            if (existing != null) return existing;

            var blue = Mat("M_Court_Blue", new Color(.13f, .27f, .52f));
            var orange = Mat("M_Court_Orange", new Color(.78f, .36f, .2f));
            var line = Mat("M_Court_Line", new Color(.95f, .95f, .93f));
            var pole = Mat("M_Hoop_Pole", new Color(.12f, .13f, .15f));
            var board = Mat("M_Backboard", new Color(.96f, .97f, .98f));
            var rimMat = Mat("M_Rim", new Color(.92f, .3f, .08f));
            var ball = Mat("M_Basketball", new Color(.93f, .42f, .1f));
            var spot = Mat("M_ThrowSpot", new Color(.2f, .9f, 1f), new Color(.2f, .9f, 1f) * 1.6f);

            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Basketball court");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.position = Centre;

            float north = Length * .5f;                       // baseline (local z)
            float boardZ = north - 1.0f;                      // backboard face
            float rimZ = boardZ - .38f;

            // Floor (walkable, 2 cm) and painted key.
            Cube(root, "Court floor", new Vector3(0, FloorTop * .5f, 0), new Vector3(Width, FloorTop, Length), blue, true);
            float keyLen = 4.8f;
            Cube(root, "Key", new Vector3(0, FloorTop + .002f, north - keyLen * .5f), new Vector3(3.6f, .004f, keyLen), orange, false);
            // Lines.
            const float lw = .06f, ly = FloorTop + .005f;
            Cube(root, "Line baseline", new Vector3(0, ly, north - lw * .5f), new Vector3(Width, .004f, lw), line, false);
            Cube(root, "Line south", new Vector3(0, ly, -north + lw * .5f), new Vector3(Width, .004f, lw), line, false);
            Cube(root, "Line west", new Vector3(-Width * .5f + lw * .5f, ly, 0), new Vector3(lw, .004f, Length), line, false);
            Cube(root, "Line east", new Vector3(Width * .5f - lw * .5f, ly, 0), new Vector3(lw, .004f, Length), line, false);
            Cube(root, "Line free throw", new Vector3(0, ly, north - keyLen), new Vector3(3.6f, .004f, lw), line, false);
            Cube(root, "Line key west", new Vector3(-1.8f, ly, north - keyLen * .5f), new Vector3(lw, .004f, keyLen), line, false);
            Cube(root, "Line key east", new Vector3(1.8f, ly, north - keyLen * .5f), new Vector3(lw, .004f, keyLen), line, false);

            // Hoop: pole behind the baseline, arm, backboard, red target square, rim of 16 links.
            Cube(root, "Hoop pole", new Vector3(0, 1.7f, north + .25f), new Vector3(.18f, 3.4f, .18f), pole, true);
            Cube(root, "Hoop arm", new Vector3(0, 3.3f, (north + .25f + boardZ) * .5f), new Vector3(.12f, .12f, north + .25f - boardZ), pole, false);
            Cube(root, "Backboard", new Vector3(0, 2.9f + .525f, boardZ + .025f), new Vector3(1.8f, 1.05f, .05f), board, true);
            float sq = .59f, sqH = .45f, sqY = RimHeight + .05f + sqH * .5f, sqZ = boardZ - .002f, t = .05f;
            Cube(root, "Target top", new Vector3(0, sqY + sqH * .5f, sqZ), new Vector3(sq, t, .004f), rimMat, false);
            Cube(root, "Target bottom", new Vector3(0, sqY - sqH * .5f, sqZ), new Vector3(sq, t, .004f), rimMat, false);
            Cube(root, "Target west", new Vector3(-sq * .5f, sqY, sqZ), new Vector3(t, sqH, .004f), rimMat, false);
            Cube(root, "Target east", new Vector3(sq * .5f, sqY, sqZ), new Vector3(t, sqH, .004f), rimMat, false);

            var rim = new GameObject("Rim").transform;
            rim.SetParent(root.transform, false);
            rim.localPosition = new Vector3(0, RimHeight, rimZ);
            const int links = 16; const float radius = .23f;
            for (int i = 0; i < links; i++)
            {
                float a = i * Mathf.PI * 2f / links;
                var link = Cube(rim.gameObject, "Rim link " + i, new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius),
                                new Vector3(.02f, .02f, 2f * Mathf.PI * radius / links + .01f), rimMat, false);
                link.transform.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
            }
            Cube(root, "Rim bracket", new Vector3(0, RimHeight, (rimZ + radius + boardZ) * .5f), new Vector3(.05f, .03f, boardZ - rimZ - radius), rimMat, false);

            // Throw spot: glowing circle 4.5 m in front of the rim (no collider).
            var throwSpot = new GameObject("ThrowSpot").transform;
            throwSpot.SetParent(root.transform, false);
            throwSpot.localPosition = new Vector3(0, FloorTop, rimZ - ThrowDistance);
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Throw circle";
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.transform.SetParent(throwSpot, false);
            ring.transform.localPosition = new Vector3(0, .012f, 0);
            ring.transform.localScale = new Vector3(1.6f, .004f, 1.6f);
            ring.GetComponent<Renderer>().sharedMaterial = spot;

            var court = root.AddComponent<IUHBasketballCourt>();
            court.Configure(throwSpot, rim);
            var so = new SerializedObject(court);
            so.FindProperty("m_BallMaterial").objectReferenceValue = ball;
            so.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        static GameObject Cube(GameObject parent, string name, Vector3 localPos, Vector3 size, Material mat, bool solid)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        static Material Mat(string name, Color color, Color? emission = null)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            if (!AssetDatabase.IsValidFolder(MaterialDir)) AssetDatabase.CreateFolder("Assets/IUH_Campus/Materials", "Basketball");
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", .25f);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
    }
}
