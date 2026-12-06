using System;
using System.Collections;
using IUHCampus.Guardian.PenaltyKick;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class PenaltyPitchPlayModeTests
{
    private Type m_PitchType;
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

    private object GetProp(string name) => m_PitchType.GetProperty(name).GetValue(m_Comp);
    private object CallMethod(string name, params object[] args) => m_PitchType.GetMethod(name).Invoke(m_Comp, args);
    private bool Blocks => (bool)m_PitchType.GetProperty("BlocksExplorationInput").GetValue(null);

    [SetUp]
    public void SetUp()
    {
        m_PitchType = FindType("IUHCampus.Guardian.PenaltyKick.IUHPenaltyPitch");
        Assert.IsNotNull(m_PitchType);

        m_Go = new GameObject("TestPenaltyPitch");
        m_Go.transform.position = new Vector3(43000f, 0f, 43000f);
        var spot = new GameObject("Spot").transform;
        spot.SetParent(m_Go.transform, false);
        spot.localPosition = new Vector3(0f, 0f, -3.2f);
        var goal = new GameObject("Goal").transform;
        goal.SetParent(m_Go.transform, false);
        goal.localPosition = new Vector3(0f, 0f, 4.6f);
        var keeper = new GameObject("Keeper").transform;
        keeper.SetParent(m_Go.transform, false);
        keeper.localPosition = new Vector3(0f, 0.9f, 4.25f);

        m_Comp = m_Go.AddComponent(m_PitchType);
        CallMethod("Configure", spot, goal, keeper);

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
    public IEnumerator TryStart_WhenInSpot_StartsAimAndBlocksExploration()
    {
        yield return null;
        bool started = (bool)CallMethod("TryStart", m_Player.transform);
        Assert.IsTrue(started);
        Assert.IsTrue((bool)GetProp("IsActive"));
        Assert.IsTrue(Blocks);
        Assert.AreEqual(PenaltyPhase.Aim, (PenaltyPhase)GetProp("CurrentPhase"));
        Assert.AreEqual(1, (int)GetProp("ShotIndex"));

        CallMethod("Exit");
        yield return null;
        Assert.IsFalse((bool)GetProp("IsActive"));
        Assert.IsFalse(Blocks);
    }
}
