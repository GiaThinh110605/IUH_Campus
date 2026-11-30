using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Every battle frames the student at 1.8 m and the monster at 3 m (2.3 m until playtest 30/11: "monster still too small"),
// whatever extras the campus monster carries.
public sealed class ArenaFramingTests
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private Type stageType, vfxType;
    private MonoBehaviour stage;
    private GameObject host, player;

    [UnitySetUp] public IEnumerator SetUp()
    {
        var scene = SceneManager.GetSceneByName("IUH_CombatArena");
        if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
        stageType = Type.GetType("IUHCampus.Guardian.Match3.Match3BattleStage, Assembly-CSharp", true);
        vfxType = Type.GetType("IUHCampus.Guardian.Match3.IUHCombatWorldVfx, Assembly-CSharp", true);
        host = new GameObject("ArenaFramingTest");
        stage = (MonoBehaviour)host.AddComponent(stageType);
        player = Body("Student", 1.7f);
    }

    [UnityTearDown] public IEnumerator TearDown()
    {
        stageType.GetMethod("Exit").Invoke(stage, null);
        UnityEngine.Object.Destroy(host);
        UnityEngine.Object.Destroy(player);
        float deadline = Time.realtimeSinceStartup + 5;
        while (SceneManager.GetSceneByName("IUH_CombatArena").isLoaded && Time.realtimeSinceStartup < deadline) yield return null;
    }

    private static GameObject Body(string name, float height)
    {
        var root = new GameObject(name);
        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "Body";
        body.transform.SetParent(root.transform, false);
        body.transform.localScale = new Vector3(0.6f, height, 0.6f);
        body.transform.localPosition = Vector3.up * height * 0.5f;
        return root;
    }

    private static GameObject SmallMonsterWithBeam()
    {
        var monster = Body("SmallMonster", 0.6f);
        var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        beam.name = "Beacon_Pillar_Beam";
        beam.transform.SetParent(monster.transform, false);
        beam.transform.localPosition = Vector3.up * 7f;
        beam.transform.localScale = new Vector3(0.5f, 7f, 0.5f);
        return monster;
    }

    private IEnumerator Fight(GameObject monster)
    {
        IEnumerator enter = (IEnumerator)stageType.GetMethod("Enter").Invoke(stage, new object[] { player.transform, monster.transform, null });
        stage.StartCoroutine(enter);
        float deadline = Time.realtimeSinceStartup + 10;
        while (stageType.GetField("m_MonsterProxy", Private).GetValue(stage) == null && Time.realtimeSinceStartup < deadline) yield return null;
        yield return null;
        Assert.IsTrue((bool)stageType.GetProperty("IsActive").GetValue(stage), "Arena did not open");
    }

    private float BodyHeight(string field)
    {
        var proxy = (GameObject)stageType.GetField(field, Private).GetValue(stage);
        Assert.IsNotNull(proxy, field);
        var args = new object[] { proxy, null, null };
        Assert.IsTrue((bool)vfxType.GetMethod("TryGetBodyBounds").Invoke(null, args), field);
        return ((Bounds)args[1]).size.y;
    }

    [UnityTest] public IEnumerator CorruptedObjectFightsAsItsHiddenMonsterWithoutProps()
    {
        var corrupted = new GameObject("CORRUPTED_TEST");
        var book = GameObject.CreatePrimitive(PrimitiveType.Cube);
        book.name = "Corrupted_Textbooks";
        book.transform.SetParent(corrupted.transform, false);
        book.transform.localScale = new Vector3(0.6f, 0.3f, 0.5f);
        var hidden = Body("AR_Monster", 0.4f);
        hidden.transform.SetParent(corrupted.transform, false);
        hidden.SetActive(false); // on PC the AR monster stays hidden until the battle
        try
        {
            yield return Fight(corrupted);
            Assert.AreEqual(3f, BodyHeight("m_MonsterProxy"), 0.05f, "hidden monster height");
            var proxy = (GameObject)stageType.GetField("m_MonsterProxy", Private).GetValue(stage);
            Assert.IsFalse(proxy.transform.Find("Corrupted_Textbooks").GetComponent<Renderer>().enabled, "disguise props stay out of the arena");
            Assert.IsTrue(proxy.transform.Find("AR_Monster/Body").GetComponent<Renderer>().enabled, "the hidden monster is shown");
        }
        finally { UnityEngine.Object.Destroy(corrupted); }
    }

    private Vector3 CameraPosition() => ((Camera)stageType.GetField("m_ArenaCamera", Private).GetValue(stage)).transform.position;

    [UnityTest] public IEnumerator FightersShareOneHeightAndCameraIgnoresBeam()
    {
        var small = SmallMonsterWithBeam();
        var tall = Body("TallMonster", 4f);
        try
        {
            yield return Fight(small);
            float student = BodyHeight("m_PlayerProxy"), monster = BodyHeight("m_MonsterProxy");
            Assert.AreEqual(1.8f, student, 0.05f, "student height");
            Assert.AreEqual(3f, monster, 0.05f, "small monster height");
            var proxy = (GameObject)stageType.GetField("m_MonsterProxy", Private).GetValue(stage);
            Assert.IsFalse(proxy.transform.Find("Beacon_Pillar_Beam").GetComponent<Renderer>().enabled, "beam must be hidden in the arena");
            Vector3 cameraWithSmall = CameraPosition();

            yield return Fight(tall);
            Assert.AreEqual(1.8f, BodyHeight("m_PlayerProxy"), 0.05f, "student height vs tall monster");
            Assert.AreEqual(3f, BodyHeight("m_MonsterProxy"), 0.05f, "tall monster height");
            Assert.Less(Vector3.Distance(cameraWithSmall, CameraPosition()), 0.05f, "camera framing must not depend on the monster");
        }
        finally
        {
            UnityEngine.Object.Destroy(small);
            UnityEngine.Object.Destroy(tall);
        }
    }
}
