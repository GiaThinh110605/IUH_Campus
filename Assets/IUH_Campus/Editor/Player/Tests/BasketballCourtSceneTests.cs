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
    static readonly Vector3 Centre = new Vector3(47f, 0f, -30f);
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
            var others = Physics.OverlapBox(Centre + Vector3.up * 1f, new Vector3(4f, .9f, 5f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)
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
