using System;
using System.Collections;
using IUHCampus.Guardian.FountainFishing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class FountainFishingPlayModeTests
{
    private Type m_FishingType;
    private GameObject m_Go;
    private GameObject m_Player;
    private Component m_Comp;

    private static Type FindType(string fullName)
    {
        var t = Type.GetType(fullName + ", Assembly-CSharp", false);
        if (t != null) return t;
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            t = asm.GetType(fullName);
            if (t != null) return t;
        }
        return null;
    }

    private object GetProp(string name) => m_FishingType.GetProperty(name).GetValue(m_Comp);
    private object CallMethod(string name, params object[] args) => m_FishingType.GetMethod(name).Invoke(m_Comp, args);
    private bool Blocks => (bool)m_FishingType.GetProperty("BlocksExplorationInput").GetValue(null);

    [SetUp]
    public void SetUp()
    {
        m_FishingType = FindType("IUHCampus.Guardian.FountainFishing.IUHFountainFishing");
        Assert.IsNotNull(m_FishingType);

        m_Go = new GameObject("TestFishing");
        m_Go.transform.position = new Vector3(42000f, 0f, 42000f);
        var spot = new GameObject("Spot").transform;
        spot.SetParent(m_Go.transform, false);
        var water = new GameObject("Water").transform;
        water.SetParent(m_Go.transform, false);
        water.localPosition = new Vector3(0f, 0.4f, 2f);

        m_Comp = m_Go.AddComponent(m_FishingType);
        CallMethod("Configure", spot, water);

        m_Player = new GameObject("TestPlayer");
        m_Player.SetActive(false);
        m_Player.transform.position = spot.position;
    }

    [TearDown]
    public void TearDown()
    {
        if (m_Comp != null && (bool)GetProp("IsActive")) CallMethod("Exit");
        if (m_Player != null) UnityEngine.Object.Destroy(m_Player);
        if (m_Go != null) UnityEngine.Object.Destroy(m_Go);
    }

    [UnityTest]
    public IEnumerator TryStart_WhenInSpot_StartsWaitingBiteAndBlocksInput()
    {
        yield return null;
        bool started = (bool)CallMethod("TryStart", m_Player.transform);
        Assert.IsTrue(started);
        Assert.IsTrue((bool)GetProp("IsActive"));
        Assert.IsTrue(Blocks);
        Assert.AreEqual(FishingPhase.WaitingBite, (FishingPhase)GetProp("CurrentPhase"));

        CallMethod("Exit");
        yield return null;
        Assert.IsFalse((bool)GetProp("IsActive"));
        Assert.IsFalse(Blocks);
    }
}
