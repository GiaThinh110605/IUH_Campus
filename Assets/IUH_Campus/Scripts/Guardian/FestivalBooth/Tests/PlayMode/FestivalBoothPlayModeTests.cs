using System;
using System.Collections;
using IUHCampus.Guardian.FestivalBooth;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class FestivalBoothPlayModeTests
{
    private const string BestKey = "IUH_FESTIVAL_BOOTH_BEST";
    private Type m_BoothType;
    private GameObject m_BoothGo;
    private GameObject m_Player;
    private Component m_Booth;
    private bool m_HadBest;
    private int m_BestBefore;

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

    private object GetProp(string name) => m_BoothType.GetProperty(name).GetValue(m_Booth);
    private object CallMethod(string name, params object[] args) => m_BoothType.GetMethod(name).Invoke(m_Booth, args);
    private bool Blocks => (bool)m_BoothType.GetProperty("BlocksExplorationInput").GetValue(null);

    [SetUp]
    public void SetUp()
    {
        m_BoothType = FindType("IUHCampus.Guardian.FestivalBooth.IUHFestivalBooth");
        Assert.IsNotNull(m_BoothType, "IUHFestivalBooth type should exist in Assembly-CSharp.");

        m_HadBest = PlayerPrefs.HasKey(BestKey);
        m_BestBefore = PlayerPrefs.GetInt(BestKey, 0);
        PlayerPrefs.DeleteKey(BestKey);

        m_BoothGo = new GameObject("TestFestivalBooth");
        m_BoothGo.transform.position = new Vector3(41000f, 0f, 41000f);

        var spot = new GameObject("ThrowSpot").transform;
        spot.SetParent(m_BoothGo.transform, false);
        spot.localPosition = new Vector3(0f, 0f, -3.5f);

        var table = new GameObject("Table").transform;
        table.SetParent(m_BoothGo.transform, false);
        table.localPosition = new Vector3(0f, 0.5f, 2f);

        var platform = new GameObject("TargetPlatform").transform;
        platform.SetParent(table, false);
        platform.localPosition = new Vector3(0f, 0.55f, 0f);

        m_Booth = m_BoothGo.AddComponent(m_BoothType);
        CallMethod("Configure", spot, table, platform);

        m_Player = new GameObject("TestPlayer");
        m_Player.SetActive(false);
        m_Player.transform.position = spot.position;
    }

    [TearDown]
    public void TearDown()
    {
        if (m_Booth != null && (bool)GetProp("IsActive"))
        {
            CallMethod("Exit");
        }
        if (m_HadBest) PlayerPrefs.SetInt(BestKey, m_BestBefore);
        else PlayerPrefs.DeleteKey(BestKey);

        if (m_Player != null) UnityEngine.Object.Destroy(m_Player);
        if (m_BoothGo != null) UnityEngine.Object.Destroy(m_BoothGo);
    }

    [UnityTest]
    public IEnumerator TryStart_WhenInSpot_ActivatesBoothAndBlocksExploration()
    {
        yield return null;
        bool started = (bool)CallMethod("TryStart", m_Player.transform);

        Assert.IsTrue(started);
        Assert.IsTrue((bool)GetProp("IsActive"));
        Assert.IsTrue(Blocks);
        Assert.AreEqual(BoothPhase.Aim, (BoothPhase)GetProp("CurrentPhase"));
        Assert.AreEqual(FestivalBoothRules.ThrowsPerRound, (int)GetProp("ThrowsLeft"));

        CallMethod("Exit");
        yield return null;
        Assert.IsFalse((bool)GetProp("IsActive"));
        Assert.IsFalse(Blocks);
    }

    [UnityTest]
    public IEnumerator TryStart_WhenOutsideSpot_ReturnsFalse()
    {
        yield return null;
        m_Player.transform.position = m_BoothGo.transform.position + new Vector3(10f, 0f, 0f);
        bool started = (bool)CallMethod("TryStart", m_Player.transform);

        Assert.IsFalse(started);
        Assert.IsFalse((bool)GetProp("IsActive"));
        Assert.IsFalse(Blocks);
    }
}
