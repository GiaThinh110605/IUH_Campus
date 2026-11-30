using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IUHCampus.EditorTools
{
    /// <summary>
    /// Playtest 30/11: the player walked through the canteen, library, terrace furniture and flower pots.
    /// Adds a MeshCollider to every solid campus mesh at walking height that has no collider yet,
    /// and a box to every flower pot. Safe to run again: meshes that already collide are skipped.
    /// Leaves, grass and window reflections stay walk-through.
    /// </summary>
    public static class IUHCampusColliderPass
    {
        public const string WorldRoot = "CAMPUS_ADVENTURE_SHARED_WORLD";
        public const string PotsRoot = "NATURE_POT_FLOWERS";
        const float MinHeight = 0.1f;   // paving/garden stone 0.12-0.32 m (feet sank into it)
        const float MaxBottom = 2.5f;

        [MenuItem("IUH/Campus/Add Missing Colliders")]
        static void Menu()
        {
            var scene = SceneManager.GetActiveScene();
            int added = Apply(scene);
            Debug.Log($"[IUH] Campus colliders added: {added}");
            if (added > 0) EditorSceneManager.MarkSceneDirty(scene);
        }

        public static int Apply(Scene scene)
        {
            int added = 0;
            var world = scene.GetRootGameObjects().FirstOrDefault(g => g.name == WorldRoot);
            if (world != null)
            {
                foreach (var r in world.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null || IsWalkThrough(r.transform) || HasSolidCollider(r.transform)) continue;
                    var b = r.bounds;
                    if (b.size.y < MinHeight || b.min.y > MaxBottom) continue;
                    var col = Undo.AddComponent<MeshCollider>(r.gameObject);
                    col.sharedMesh = mf.sharedMesh;
                    added++;
                }
            }

            var pots = scene.GetRootGameObjects().FirstOrDefault(g => g.name == PotsRoot);
            if (pots != null)
            {
                foreach (Transform pot in pots.transform)
                {
                    if (pot.GetComponentsInChildren<Collider>(true).Any(c => !c.isTrigger)) continue;
                    var renderers = pot.GetComponentsInChildren<Renderer>(true);
                    if (renderers.Length == 0) continue;
                    var b = renderers[0].bounds;
                    foreach (var r in renderers) b.Encapsulate(r.bounds);
                    // From the ground up to the top of the bush; a little narrower than the leaves.
                    float bottom = Mathf.Min(0f, b.min.y);
                    var world0 = new Vector3(b.center.x, (bottom + b.max.y) * 0.5f, b.center.z);
                    var box = Undo.AddComponent<BoxCollider>(pot.gameObject);
                    box.center = pot.InverseTransformPoint(world0);
                    var s = pot.lossyScale;
                    box.size = new Vector3(b.size.x * 0.8f / s.x, (b.max.y - bottom) / s.y, b.size.z * 0.8f / s.z);
                    added++;
                }
            }
            added += AddPorticoLanding(world);
            return added;
        }

        /// <summary>The portico steps rose to 0.6 m and dropped back to the ground before the building.</summary>
        static int AddPorticoLanding(GameObject world)
        {
            var portico = world != null ? world.transform.Find("University entrance portico_100") : null;
            var steps = portico != null ? portico.Find("Warm granite") : null;
            if (steps == null || portico.Find("Portico landing") != null) return 0;
            var s = steps.GetComponent<Renderer>().bounds;               // 3 steps, top at 0.6 m
            const float buildingFront = 57.8f;                          // Central university plinth
            var landing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Undo.RegisterCreatedObjectUndo(landing, "Portico landing");
            landing.name = "Portico landing";
            landing.transform.SetParent(portico, true);
            landing.transform.position = new Vector3(s.center.x, s.max.y * 0.5f, (s.max.z + buildingFront) * 0.5f);
            landing.transform.rotation = Quaternion.identity;
            landing.transform.localScale = new Vector3(s.size.x, s.max.y, buildingFront - s.max.z);
            landing.GetComponent<Renderer>().sharedMaterial = steps.GetComponent<Renderer>().sharedMaterial;
            return 1;
        }

        static bool IsWalkThrough(Transform t)
        {
            for (var p = t; p != null; p = p.parent)
            {
                string n = p.name.ToLowerInvariant();
                if (n.Contains("hedge") || n.Contains("lawn") || n.Contains("reflection") || n.Contains("planting")) return true;
            }
            return false;
        }

        static bool HasSolidCollider(Transform t)
        {
            for (var p = t; p != null; p = p.parent)
                if (p.GetComponents<Collider>().Any(c => c.enabled && !c.isTrigger)) return true;
            return false;
        }
    }
}
