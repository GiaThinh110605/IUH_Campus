using System.Linq;
using IUHCampus.Guardian.Basketball;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IUHCampus.EditorTools
{
    /// <summary>
    /// Builds the small one-hoop basketball court on the lawn in front of the stage (centre (47, 0, -30), 8 x 10 m,
    /// hoop at the north end, facing the stage; the throw circle is 12 m from MONSTER_03_PHANTOM) from primitives, with its IUHBasketballCourt. Running Apply again returns the existing court;
    /// Rebuild replaces it with the latest visual geometry.
    /// </summary>
    public static class IUHBasketballCourtBuilder
    {
        public const string RootName = "BASKETBALL_COURT";
        const string MaterialDir = "Assets/IUH_Campus/Materials/Basketball";
        static readonly Vector3 Centre = new Vector3(48f, 0f, -30f);
        // 11 x 10.5 m so the 3-point arc fits around the free-throw circle like the reference (basketball_minigame_demo).
        const float Width = 11f, Length = 10.5f, RimHeight = 3.05f, ThrowDistance = 4.5f;
        const float KeyWidth = 3f, FreeThrowRadius = 1.5f, ThreePointRadius = 6.4f, CornerInset = .5f;
        // Visual-only paving around campus is up to 0.05 m high; the court sits just above it.
        const float FloorTop = .07f;

        [MenuItem("IUH/Campus/Add Basketball Court")]
        static void Menu()
        {
            var scene = SceneManager.GetActiveScene();
            var court = Apply(scene);
            Selection.activeGameObject = court;
            EditorSceneManager.MarkSceneDirty(scene);
        }

        [MenuItem("IUH/Campus/Rebuild Basketball Court")]
        static void MenuRebuild()
        {
            var scene = SceneManager.GetActiveScene();
            var court = Rebuild(scene);
            Selection.activeGameObject = court;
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

            var blue = Mat("M_Court_Blue", new Color(.14f, .31f, .56f));
            var orange = Mat("M_Court_Orange", new Color(.79f, .38f, .22f));
            var line = Mat("M_Court_Line", new Color(.96f, .96f, .94f));
            var pole = Mat("M_Hoop_Pole", new Color(.14f, .16f, .20f), null, .55f);
            var pad = Mat("M_Hoop_Pad", new Color(.10f, .20f, .40f), null, .20f);
            var board = Mat("M_Backboard", new Color(.97f, .98f, .99f), null, .45f);
            var rimMat = Mat("M_Rim", new Color(.94f, .30f, .08f), null, .5f);
            var netMat = Mat("M_Net", new Color(.95f, .96f, .98f), null, .15f);
            var ball = Mat("M_Basketball", new Color(.93f, .42f, .1f));
            var spot = Mat("M_ThrowSpot", new Color(.18f, .90f, 1f), new Color(.18f, .90f, 1f) * 1.4f);

            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Basketball court");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.position = Centre;

            float north = Length * .5f;                       // baseline (local z)
            float boardZ = north - 1.0f;                      // backboard face
            float rimZ = boardZ - .38f;
            // The free-throw line passes through the throw circle (4.5 m from the rim); the key reaches it.
            float freeThrowZ = rimZ - ThrowDistance;
            float keyLen = north - freeThrowZ;
            float keyZ = north - keyLen * .5f;

            // Floor (walkable) and painted key.
            Cube(root, "Court floor", new Vector3(0, FloorTop * .5f, 0), new Vector3(Width, FloorTop, Length), blue, true);
            Cube(root, "Key", new Vector3(0, FloorTop + .002f, keyZ), new Vector3(KeyWidth, .004f, keyLen), orange, false);

            // Straight court lines.
            const float lw = .065f, ly = FloorTop + .005f;
            Cube(root, "Line baseline", new Vector3(0, ly, north - lw * .5f), new Vector3(Width, .004f, lw), line, false);
            Cube(root, "Line south", new Vector3(0, ly, -north + lw * .5f), new Vector3(Width, .004f, lw), line, false);
            Cube(root, "Line west", new Vector3(-Width * .5f + lw * .5f, ly, 0), new Vector3(lw, .004f, Length), line, false);
            Cube(root, "Line east", new Vector3(Width * .5f - lw * .5f, ly, 0), new Vector3(lw, .004f, Length), line, false);
            Cube(root, "Line free throw", new Vector3(0, ly, freeThrowZ), new Vector3(KeyWidth, .004f, lw), line, false);
            Cube(root, "Line key west", new Vector3(-KeyWidth * .5f, ly, keyZ), new Vector3(lw, .004f, keyLen), line, false);
            Cube(root, "Line key east", new Vector3(KeyWidth * .5f, ly, keyZ), new Vector3(lw, .004f, keyLen), line, false);

            // Free-throw circle around the throw spot, 3-point arc around both, half centre circle at the far line.
            var markings = new GameObject("CourtMarkings");
            markings.transform.SetParent(root.transform, false);
            BuildArcLine(markings, "FreeThrowCircle", new Vector3(0f, ly, freeThrowZ), FreeThrowRadius, 0f, 360f, 36, lw, line);
            float corner = Width * .5f - CornerInset;
            float phi = Mathf.Acos(corner / ThreePointRadius) * Mathf.Rad2Deg;          // where the arc meets the corner lines
            BuildArcLine(markings, "ThreePointArc", new Vector3(0f, ly, rimZ), ThreePointRadius, 180f + phi, 360f - phi, 36, lw, line);
            float arcEndZ = rimZ - ThreePointRadius * Mathf.Sin(phi * Mathf.Deg2Rad);
            float cornerLen = north - arcEndZ;
            Cube(markings, "Line 3pt corner west", new Vector3(-corner, ly, arcEndZ + cornerLen * .5f), new Vector3(lw, .004f, cornerLen), line, false);
            Cube(markings, "Line 3pt corner east", new Vector3(corner, ly, arcEndZ + cornerLen * .5f), new Vector3(lw, .004f, cornerLen), line, false);
            BuildArcLine(markings, "CentreCircle", new Vector3(0f, ly, -north), FreeThrowRadius, 0f, 180f, 18, lw, line);

            // Hoop structure: base plate, padded lower pole, steel upper pole, angled brace, framed backboard.
            float poleZ = north + .25f;
            Cube(root, "Hoop base", new Vector3(0, FloorTop + .04f, poleZ), new Vector3(.48f, .08f, .48f), pole, false);
            Cube(root, "Hoop pole", new Vector3(0, 1.75f, poleZ), new Vector3(.18f, 3.5f, .18f), pole, true);
            Cube(root, "Hoop pad", new Vector3(0, 1.02f, poleZ), new Vector3(.24f, 1.85f, .24f), pad, false);
            Cube(root, "Hoop arm", new Vector3(0, 3.35f, (poleZ + boardZ) * .5f), new Vector3(.13f, .13f, poleZ - boardZ), pole, false);

            // Diagonal support strut from the pole up to the horizontal arm
            Vector3 strutBot = new Vector3(0f, 2.45f, poleZ);
            Vector3 strutTop = new Vector3(0f, 3.35f, boardZ + .22f);
            Vector3 strutDir = strutTop - strutBot;
            var strut = Cube(root, "Hoop strut", (strutBot + strutTop) * .5f, new Vector3(.08f, .08f, strutDir.magnitude), pole, false);
            strut.transform.localRotation = Quaternion.LookRotation(strutDir);

            // Backboard + dark metal outer frame + red shooter's square
            float boardCenterY = 2.9f + .525f;
            const float bw = 1.8f, bh = 1.05f, frameT = .045f;
            Cube(root, "Backboard", new Vector3(0, boardCenterY, boardZ + .025f), new Vector3(bw, bh, .05f), board, true);
            Cube(root, "Frame top",    new Vector3(0, boardCenterY + bh * .5f, boardZ + .022f), new Vector3(bw + frameT, frameT, .06f), pole, false);
            Cube(root, "Frame bottom", new Vector3(0, boardCenterY - bh * .5f, boardZ + .022f), new Vector3(bw + frameT, frameT, .06f), pole, false);
            Cube(root, "Frame west",   new Vector3(-bw * .5f, boardCenterY, boardZ + .022f),    new Vector3(frameT, bh + frameT, .06f), pole, false);
            Cube(root, "Frame east",   new Vector3(bw * .5f, boardCenterY, boardZ + .022f),     new Vector3(frameT, bh + frameT, .06f), pole, false);

            float sq = .59f, sqH = .45f, sqY = RimHeight + .05f + sqH * .5f, sqZ = boardZ - .002f, t = .05f;
            Cube(root, "Target top",    new Vector3(0, sqY + sqH * .5f, sqZ), new Vector3(sq, t, .004f), rimMat, false);
            Cube(root, "Target bottom", new Vector3(0, sqY - sqH * .5f, sqZ), new Vector3(sq, t, .004f), rimMat, false);
            Cube(root, "Target west",   new Vector3(-sq * .5f, sqY, sqZ),     new Vector3(t, sqH, .004f), rimMat, false);
            Cube(root, "Target east",   new Vector3(sq * .5f, sqY, sqZ),      new Vector3(t, sqH, .004f), rimMat, false);

            // Rim + woven white net
            var rim = new GameObject("Rim").transform;
            rim.SetParent(root.transform, false);
            rim.localPosition = new Vector3(0, RimHeight, rimZ);
            const int links = 16; const float radius = .23f;
            for (int i = 0; i < links; i++)
            {
                float a = i * Mathf.PI * 2f / links;
                var link = Cube(rim.gameObject, "Rim link " + i, new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius),
                                new Vector3(.022f, .022f, 2f * Mathf.PI * radius / links + .01f), rimMat, false);
                link.transform.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
            }
            Cube(root, "Rim bracket", new Vector3(0, RimHeight, (rimZ + radius + boardZ) * .5f), new Vector3(.06f, .035f, boardZ - rimZ - radius), rimMat, false);

            // Criss-cross basketball net (12 pairs of thin white cords tapering downward)
            var net = new GameObject("Net");
            net.transform.SetParent(rim, false);
            const int netStrands = 12;
            const float netH = .42f, topR = radius - .015f, botR = .14f;
            for (int i = 0; i < netStrands; i++)
            {
                float a0 = i * Mathf.PI * 2f / netStrands;
                float a1 = (i + 1.5f) * Mathf.PI * 2f / netStrands;
                float a2 = (i - 1.5f) * Mathf.PI * 2f / netStrands;
                Vector3 pTop = new Vector3(Mathf.Cos(a0) * topR, -.01f, Mathf.Sin(a0) * topR);
                Cord(net, "NetA_" + i, pTop, new Vector3(Mathf.Cos(a1) * botR, -netH, Mathf.Sin(a1) * botR), netMat);
                Cord(net, "NetB_" + i, pTop, new Vector3(Mathf.Cos(a2) * botR, -netH, Mathf.Sin(a2) * botR), netMat);
            }

            // Throw spot: glowing cyan hollow ring 4.5 m in front of the rim (no collider).
            var throwSpot = new GameObject("ThrowSpot").transform;
            throwSpot.SetParent(root.transform, false);
            throwSpot.localPosition = new Vector3(0, FloorTop, rimZ - ThrowDistance);
            BuildArcLine(throwSpot.gameObject, "Throw ring", new Vector3(0f, .012f, 0f), .82f, 0f, 360f, 28, .085f, spot);

            var court = root.AddComponent<IUHBasketballCourt>();
            court.Configure(throwSpot, rim);
            var so = new SerializedObject(court);
            so.FindProperty("m_BallMaterial").objectReferenceValue = ball;
            so.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        static void BuildArcLine(GameObject parent, string prefix, Vector3 center, float radius, float startDeg, float endDeg, int segments, float thickness, Material mat)
        {
            var holder = new GameObject(prefix);
            holder.transform.SetParent(parent.transform, false);
            float step = (endDeg - startDeg) / segments;
            for (int i = 0; i < segments; i++)
            {
                float a0 = (startDeg + i * step) * Mathf.Deg2Rad;
                float a1 = (startDeg + (i + 1) * step) * Mathf.Deg2Rad;
                Vector3 p0 = center + new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                Vector3 p1 = center + new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
                Vector3 mid = (p0 + p1) * .5f;
                Vector3 dir = p1 - p0;
                var seg = Cube(holder, prefix + "_" + i, mid, new Vector3(thickness, .0045f, dir.magnitude + thickness * .25f), mat, false);
                if (dir.sqrMagnitude > .00001f) seg.transform.localRotation = Quaternion.LookRotation(dir);
            }
        }

        static void Cord(GameObject parent, string name, Vector3 a, Vector3 b, Material mat)
        {
            Vector3 mid = (a + b) * .5f;
            Vector3 dir = b - a;
            var go = Cube(parent, name, mid, new Vector3(.011f, .011f, dir.magnitude), mat, false);
            if (dir.sqrMagnitude > .00001f) go.transform.localRotation = Quaternion.LookRotation(dir);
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

        static Material Mat(string name, Color color, Color? emission = null, float smoothness = .25f)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            if (!AssetDatabase.IsValidFolder(MaterialDir)) AssetDatabase.CreateFolder("Assets/IUH_Campus/Materials", "Basketball");
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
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
