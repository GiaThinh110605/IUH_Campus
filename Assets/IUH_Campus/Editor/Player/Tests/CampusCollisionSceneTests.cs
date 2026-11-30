using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Playtest 30/11: the player walked through the canteen, the library and other campus props.
// Each building only had one "Building shell" box, smaller than the visible mesh (columns, steps,
// terrace tables and railings stuck out with no collision at all).
public sealed class CampusCollisionSceneTests
{
    const string ScenePath = "Assets/IUH_Campus/Scenes/IUH_SharedCampus_Concept.unity";
    // Playtest 30/11 (2): paving and garden stone 0.12-0.32 m high had no collider either, so the
    // player walked on the ground below them with the feet sunk in. Anything above 0.1 m collides.
    const float MinHeight = 0.1f;
    const float MaxBottom = 2.5f;    // higher than this it is above the player's head

    static void WithScene(Action<Scene> body)
    {
        var scene = SceneManager.GetSceneByPath(ScenePath);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try { body(scene); }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }

    static GameObject Root(Scene scene, string name) => scene.GetRootGameObjects().First(g => g.name == name);

    static bool IsWalkThrough(Transform t)
    {
        // Leaves, grass and window reflection quads are meant to be passed through.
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

    [Test] public void CampusBuildingsAndProps_AtWalkingHeight_HaveColliders()
    {
        WithScene(scene =>
        {
            var missing = new List<string>();
            foreach (var r in Root(scene, "CAMPUS_ADVENTURE_SHARED_WORLD").GetComponentsInChildren<MeshRenderer>())
            {
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || IsWalkThrough(r.transform)) continue;
                var b = r.bounds;
                if (b.size.y < MinHeight || b.min.y > MaxBottom) continue;
                if (!HasSolidCollider(r.transform)) missing.Add(r.transform.parent.name + "/" + r.name);
            }
            CollectionAssert.IsEmpty(missing, "walk-through meshes:\n" + string.Join("\n", missing));
        });
    }

    [Test] public void CanteenAndLibrary_Edges_AreSolid()
    {
        WithScene(scene =>
        {
            foreach (var building in new[] { "Canteen_8", "Library west wing_2" })
            {
                var t = Root(scene, "CAMPUS_ADVENTURE_SHARED_WORLD").transform.Find(building);
                var visible = t.GetComponentsInChildren<MeshRenderer>().Select(r => r.bounds)
                    .Aggregate((a, b) => { a.Encapsulate(b); return a; });
                var solid = t.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger).Select(c => c.bounds)
                    .Aggregate((a, b) => { a.Encapsulate(b); return a; });
                Assert.Less(Mathf.Abs(visible.size.x - solid.size.x), 0.3f, building + " width");
                Assert.Less(Mathf.Abs(visible.size.z - solid.size.z), 0.3f, building + " depth");
            }
        });
    }

    // 30/11: the canteen terrace's floating slab tables/stools and flat umbrellas are replaced by
    // the Poly Pizza table, stool and patio umbrella (ThirdParty/PolyPizza/CampusSeating).
    [Test] public void CanteenTerrace_UsesPolyPizzaSeating()
    {
        WithScene(scene =>
        {
            var terrace = Root(scene, "CAMPUS_ADVENTURE_SHARED_WORLD").transform.Find("Canteen terrace_9");
            Assert.IsNull(terrace.Find("Teak timber"), "old slab tables and stools removed");
            Assert.IsNull(terrace.Find("Dark bronze"), "old umbrella poles removed");

            var awning = terrace.Find("Canteen awning").GetComponent<MeshFilter>().sharedMesh;
            var awningTf = terrace.Find("Canteen awning");
            foreach (var v in awning.vertices)
                Assert.Greater(awningTf.TransformPoint(v).z, -19.5f, "old flat umbrellas cut out of the awning mesh");

            int Count(string prefab) => terrace.GetComponentsInChildren<Transform>()
                .Count(t => UnityEditor.PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) &&
                            UnityEditor.PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject).EndsWith(prefab + ".prefab"));
            Assert.AreEqual(3, Count("PF_Campus_WoodTable"));
            Assert.AreEqual(18, Count("PF_Campus_WoodStool"));
            Assert.AreEqual(3, Count("PF_Campus_PatioUmbrella"));
        });
    }

    // The three portico steps rose to 0.6 m and then dropped back to the ground in front of the building.
    [Test] public void PorticoSteps_LeadToALanding()
    {
        WithScene(scene =>
        {
            Physics.SyncTransforms();
            foreach (float x in new[] { -6f, 0f, 6f })
                foreach (float z in new[] { 55.8f, 56.6f, 57.4f })
                {
                    Assert.IsTrue(Physics.Raycast(new Vector3(x, 3f, z), Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore));
                    Assert.Greater(hit.point.y, 0.5f, $"landing behind the portico steps at ({x}, {z})");
                }
        });
    }

    // Playtest 30/11 (6): an invisible step around the hot air balloon basket. Basket_Floor's box was sized 3.8 m in
    // local units on a cylinder scaled 3.6, so it covered 13.7 m x 13.7 m, 0.3 m high, while the basket is 3.6 m wide.
    [Test] public void BoxColliders_DoNotStickOutOfTheirOwnMesh()
    {
        WithScene(scene =>
        {
            var wide = new List<string>();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var box in root.GetComponentsInChildren<BoxCollider>())
                {
                    var r = box.GetComponent<Renderer>();
                    if (box.isTrigger || r == null || !r.enabled) continue;
                    var c = box.bounds; var v = r.bounds;
                    if (c.size.x > v.size.x + 1f || c.size.z > v.size.z + 1f)
                        wide.Add($"{box.transform.parent?.name}/{box.name}: collider {c.size.x:F1}x{c.size.z:F1}, mesh {v.size.x:F1}x{v.size.z:F1}");
                }
            CollectionAssert.IsEmpty(wide, "invisible floor around:\n" + string.Join("\n", wide));
        });
    }

    [Test] public void FlowerPots_AreSolid()
    {
        WithScene(scene =>
        {
            var pots = Root(scene, "NATURE_POT_FLOWERS").transform.Cast<Transform>().ToList();
            Assert.That(pots.Count, Is.GreaterThan(0));
            var bare = pots.Where(p => !p.GetComponentsInChildren<Collider>().Any(c => !c.isTrigger)).Select(p => p.name).ToList();
            CollectionAssert.IsEmpty(bare, "pots without collision");
        });
    }
}
