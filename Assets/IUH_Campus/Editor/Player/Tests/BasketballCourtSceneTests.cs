using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 30/11: a small one-hoop basketball court on the lawn in front of the stage (minigame IUHBasketballCourt).
public sealed class BasketballCourtSceneTests
{
    const string ScenePath = "Assets/IUH_Campus/Scenes/IUH_SharedCampus_Concept.unity";
    static readonly Vector3 Centre = new Vector3(48f, 0f, -30f);
    static readonly Vector3 Phantom = new Vector3(37f, 0f, -24f);   // MONSTER_03_PHANTOM starts match-3 within 5 m

    static void WithScene(Action<Scene> body)
    {
        var scene = SceneManager.GetSceneByPath(ScenePath);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try { body(scene); }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }

    static GameObject[] Courts(Scene s) => s.GetRootGameObjects().Where(g => g.name == "BASKETBALL_COURT").ToArray();

    static Transform Find(GameObject court, string name) =>
        court.GetComponentsInChildren<Transform>(true).First(t => t.name == name);

    [Test] public void Court_ExistsOnce_InFrontOfTheStage_WithThePlayableComponent()
    {
        WithScene(s =>
        {
            var courts = Courts(s);
            Assert.AreEqual(1, courts.Length);
            Assert.Less(Vector3.Distance(courts[0].transform.position, Centre), 1f);
            var court = courts[0].GetComponents<Component>().FirstOrDefault(c => c != null && c.GetType().Name == "IUHBasketballCourt");
            Assert.IsNotNull(court);
            var so = new UnityEditor.SerializedObject(court);
            Assert.IsNotNull(so.FindProperty("m_ThrowSpot").objectReferenceValue);
            Assert.IsNotNull(so.FindProperty("m_Rim").objectReferenceValue);
            Assert.IsNotNull(so.FindProperty("m_BallMaterial").objectReferenceValue);
        });
    }

    [Test] public void Rim_IsRegulationHeight_AndTheThrowSpotIsFourAndAHalfMetresAway()
    {
        WithScene(s =>
        {
            var court = Courts(s)[0];
            var rim = Find(court, "Rim").position;
            var spot = Find(court, "ThrowSpot").position;
            Assert.AreEqual(3.05f, rim.y, .02f);
            Assert.AreEqual(4.5f, Vector2.Distance(new Vector2(rim.x, rim.z), new Vector2(spot.x, spot.z)), .1f);
            Assert.Greater(Vector2.Distance(new Vector2(spot.x, spot.z), new Vector2(Phantom.x, Phantom.z)), 8f, "walking to the throw circle must not start a monster fight");
        });
    }

    [Test] public void Court_DoesNotOverlapOtherSolids_AndIsWalkable()
    {
        WithScene(s =>
        {
            var court = Courts(s)[0];
            Physics.SyncTransforms();
            var floor = Find(court, "Court floor").GetComponent<Renderer>().bounds;
            var others = Physics.OverlapBox(new Vector3(floor.center.x, 1f, floor.center.z), new Vector3(floor.extents.x, .9f, floor.extents.z), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)
                .Where(c => !c.transform.IsChildOf(court.transform) && c.gameObject.scene == s && c.name != "Campus ground")
                .Select(c => c.name).ToList();
            CollectionAssert.IsEmpty(others, "something solid stands on the court");
            Assert.IsTrue(Physics.Raycast(Find(court, "ThrowSpot").position + Vector3.up * 2f, Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore));
            Assert.Less(hit.point.y, .1f, "court floor is a step the player walks onto without noticing");
        });
    }

    // The sports-corner paving (0.045-0.05 m, no collider) hid a 2 cm court floor.
    [Test] public void CourtFloor_IsAboveThePaving()
    {
        WithScene(s =>
        {
            var floor = Find(Courts(s)[0], "Court floor").GetComponent<Renderer>().bounds;
            Assert.GreaterOrEqual(floor.max.y, .065f);
        });
    }

    // Playtest 30/11: the circles did not match the reference (basketball_minigame_demo): the throw circle sat 1 m
    // past the free-throw line and the 3-point arc (3.65 m) cut through the key and the free-throw circle.
    static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

    [Test] public void ThrowSpot_IsInTheFreeThrowCircle_OnTheFreeThrowLine()
    {
        WithScene(s =>
        {
            var court = Courts(s)[0];
            var spot = Flat(Find(court, "ThrowSpot").position);
            Assert.Less(Vector2.Distance(spot, Flat(Find(court, "Line free throw").position)), .05f, "throw circle centred on the free-throw line");
            var circle = Find(court, "FreeThrowCircle").Cast<Transform>().Select(t => Vector2.Distance(Flat(t.position), spot)).ToList();
            Assert.Greater(circle.Count, 8);
            foreach (float d in circle) Assert.AreEqual(1.5f, d, .05f, "free-throw circle (r 1.5 m) centred on the throw spot");
        });
    }

    [Test] public void ThreePointArc_EnclosesTheKeyAndTheFreeThrowCircle()
    {
        WithScene(s =>
        {
            var court = Courts(s)[0];
            var rim = Flat(Find(court, "Rim").position);
            float arc = Find(court, "ThreePointArc").Cast<Transform>().Min(t => Vector2.Distance(Flat(t.position), rim));
            float ftTop = Find(court, "FreeThrowCircle").Cast<Transform>().Max(t => Vector2.Distance(Flat(t.position), rim));
            Assert.Greater(arc, ftTop + .2f, "3-point arc outside the free-throw circle");
            var floor = Find(court, "Court floor").GetComponent<Renderer>().bounds;
            foreach (Transform t in Find(court, "ThreePointArc"))
                Assert.IsTrue(floor.min.x < t.position.x && t.position.x < floor.max.x && floor.min.z < t.position.z, "arc stays on the court");
            Assert.IsNotNull(court.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "CentreCircle"), "half of the centre circle at the far line");
        });
    }

    [Test] public void Court_IsClearOfThePhantomFight()
    {
        WithScene(s =>
        {
            var floor = Find(Courts(s)[0], "Court floor").GetComponent<Renderer>().bounds;
            var nearest = floor.ClosestPoint(new Vector3(Phantom.x, floor.center.y, Phantom.z));
            Assert.Greater(Vector2.Distance(Flat(nearest), Flat(Phantom)), 5f, "no part of the court inside the monster's 5 m fight radius");
        });
    }

    [Test] public void Apply_IsIdempotent()
    {
        WithScene(s =>
        {
            var builder = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("IUHCampus.EditorTools.IUHBasketballCourtBuilder")).First(t => t != null);
            var first = Courts(s)[0];
            var again = (GameObject)builder.GetMethod("Apply").Invoke(null, new object[] { s });
            Assert.AreSame(first, again);
            Assert.AreEqual(1, Courts(s).Length);
        });
    }
}
