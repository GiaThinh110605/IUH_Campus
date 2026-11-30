using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// During the story prologue a check-in spot must not fire on its own; the story completes it once.
public sealed class StoryCheckInFlowTests
{
    private const string SpotId = "SPOT_TEST_STORY_FLOW";
    private Type spotType;
    private GameObject student, spotGo;
    private Component spot;

    [SetUp] public void SetUp()
    {
        PlayerPrefs.DeleteKey("IUH_CHECKIN_" + SpotId);
        spotType = Type.GetType("IUHCampus.Guardian.IUHCheckInSpot, Assembly-CSharp", true);
        student = new GameObject("Campus Student");
        spotGo = new GameObject("CHECKIN_SPOT_TEST");
        spotGo.SetActive(false);
        spot = spotGo.AddComponent(spotType);
        spotType.GetField("m_SpotId", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(spot, SpotId);
        spotGo.SetActive(true);
    }

    [TearDown] public void TearDown()
    {
        StoryControlled = false;
        UnityEngine.Object.Destroy(spotGo);
        UnityEngine.Object.Destroy(student);
        PlayerPrefs.DeleteKey("IUH_CHECKIN_" + SpotId);
    }

    private bool StoryControlled
    {
        set => spotType.GetProperty("StoryControlled").SetValue(null, value);
    }

    private bool Completed => (bool)spotType.GetProperty("HasCompleted").GetValue(spot);
    private bool CompleteNow() => (bool)spotType.GetMethod("CompleteNow").Invoke(spot, null);

    [UnityTest] public IEnumerator StoryControlledSpotWaitsForStoryThenCompletesOnce()
    {
        StoryControlled = true;
        student.transform.position = spotGo.transform.position;
        float until = Time.realtimeSinceStartup + 2f;
        while (Time.realtimeSinceStartup < until) yield return null;
        Assert.IsFalse(Completed, "spot fired on its own during the story prologue");

        Assert.IsTrue(CompleteNow(), "story check-in must complete the spot");
        Assert.IsTrue(Completed);
        Assert.IsFalse(CompleteNow(), "a spot rewards only once");
    }

    [UnityTest] public IEnumerator FreeRoamSpotStillChecksInByStandingOnIt()
    {
        StoryControlled = false;
        student.transform.position = spotGo.transform.position;
        float until = Time.realtimeSinceStartup + 2f;
        while (!Completed && Time.realtimeSinceStartup < until) yield return null;
        Assert.IsTrue(Completed, "outside the story, standing on a spot still checks in");
    }
}
