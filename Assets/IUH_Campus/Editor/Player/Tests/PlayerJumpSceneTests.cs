using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Playtest 30/11 (5): the jump hung in the air too long, and the player walked in the air in places.
public sealed class PlayerJumpSceneTests
{
    const string ScenePath = "Assets/IUH_Campus/Scenes/IUH_SharedCampus_Concept.unity";

    static void WithPlayer(System.Action<GameObject> body)
    {
        var scene = SceneManager.GetSceneByPath(ScenePath);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try { body(scene.GetRootGameObjects().First(g => g.name == "Campus Student")); }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }

    // In game (30/11) JumpHeight 1.4 / gravity -15 peaked at 1.76 m and stayed 1.08 s in the air: ThirdPersonController
    // also kept "Grounded" (no gravity) on the way up through the first 0.45 m and for 0.25 s at the apex. With that fixed
    // the jump is ballistic, so the air time follows from these two values.
    [Test] public void Jump_AirTimeIsShort_HeightStillClearsABench()
    {
        WithPlayer(player =>
        {
            var tpc = new SerializedObject(player.GetComponents<Component>().First(c => c != null && c.GetType().Name == "ThirdPersonController"));
            float height = tpc.FindProperty("JumpHeight").floatValue;
            float gravity = -tpc.FindProperty("Gravity").floatValue;
            float airTime = 2f * Mathf.Sqrt(2f * height / gravity);
            Assert.LessOrEqual(airTime, .7f, "air time (was about 1 s)");
            Assert.GreaterOrEqual(height, 1f, "still high enough to hop onto a bench or planter");
        });
    }

    [Test] public void Player_HasGroundSnap()
    {
        WithPlayer(player => Assert.IsTrue(player.GetComponents<Component>().Any(c => c != null && c.GetType().Name == "IUHPlayerGroundSnap")));
    }
}

// Playtest 30/11 (5): the "fell through the floor" rescue fired at y < 0.05, but a player standing on the y = 0 plaza
// has its root at about 0. Every landing teleported the root to 0.25 m, where the controller still counts as grounded.
public sealed class FallThroughRescueTests
{
    static bool IsBelowWorld(float y)
    {
        var type = System.AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType("IUHCampus.World.IUHConceptPreviewController")).First(t => t != null);
        var method = type.GetMethod("IsBelowWorld");
        Assert.IsNotNull(method, "IUHConceptPreviewController.IsBelowWorld(float)");
        return (bool)method.Invoke(null, new object[] { y });
    }

    [Test] public void StandingOnTheGround_IsNotRescued()
    {
        Assert.IsFalse(IsBelowWorld(0f));
        Assert.IsFalse(IsBelowWorld(-0.02f), "capsule resting on y = 0");
        Assert.IsFalse(IsBelowWorld(0.03f));
    }

    [Test] public void FallenThroughTheGround_IsRescued()
    {
        Assert.IsTrue(IsBelowWorld(-1f));
    }
}
