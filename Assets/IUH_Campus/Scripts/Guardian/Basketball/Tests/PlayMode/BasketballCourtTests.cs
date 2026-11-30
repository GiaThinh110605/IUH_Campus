using System;
using System.Collections;
using System.Reflection;
using IUHCampus.Guardian.Basketball;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Assembly-CSharp cannot be referenced by an asmdef, so the court is driven through reflection.
public sealed class BasketballCourtTests
{
    const string BestKey = "IUH_BASKETBALL_BEST";
    Type courtType, phaseType;
    GameObject courtGo, player, inventoryGo;
    Component court, tpc, inventory;
    int goldBefore, bestBefore; bool hadBest;

    static Type T(string name) => Type.GetType(name + ", Assembly-CSharp", true);
    object Get(string p) => courtType.GetProperty(p).GetValue(court);
    void Call(string m, params object[] a) => courtType.GetMethod(m).Invoke(court, a);
    int Gold => (int)inventory.GetType().GetProperty("Gold").GetValue(inventory);
    static bool Blocks => (bool)T("IUHCampus.Guardian.Basketball.IUHBasketballCourt").GetProperty("BlocksExplorationInput").GetValue(null);

    [SetUp] public void SetUp()
    {
        courtType = T("IUHCampus.Guardian.Basketball.IUHBasketballCourt");
        phaseType = courtType.GetNestedType("Phase");
        hadBest = PlayerPrefs.HasKey(BestKey); bestBefore = PlayerPrefs.GetInt(BestKey, 0);
        PlayerPrefs.DeleteKey(BestKey);

        var invType = T("IUHCampus.Guardian.IUHGuardianInventory");
        inventory = (Component)invType.GetProperty("Instance").GetValue(null);
        if (inventory == null) { inventoryGo = new GameObject("TestInventory"); inventory = inventoryGo.AddComponent(invType); }
        goldBefore = Gold;

        courtGo = new GameObject("TestCourt");
        courtGo.transform.position = new Vector3(40000, 0, 40000);
        var spot = new GameObject("ThrowSpot").transform; spot.SetParent(courtGo.transform, false);
        var rim = new GameObject("Rim").transform; rim.SetParent(courtGo.transform, false); rim.localPosition = new Vector3(0, 3.05f, 4.5f);
        court = courtGo.AddComponent(courtType);
        Call("Configure", spot, rim);
        courtType.GetProperty("FlightSeconds").SetValue(court, .05f);

        // Inactive so the controller never runs; the court only toggles its enabled flag.
        player = new GameObject("TestPlayer"); player.SetActive(false);
        player.transform.position = courtGo.transform.position;
        tpc = player.AddComponent(Type.GetType("StarterAssets.ThirdPersonController, Unity.StarterAssets", false)
                                  ?? FindType("StarterAssets.ThirdPersonController"));
        ((Behaviour)tpc).enabled = true;
    }

    static Type FindType(string n) { foreach (var a in AppDomain.CurrentDomain.GetAssemblies()) { var t = a.GetType(n); if (t != null) return t; } return null; }

    [TearDown] public void TearDown()
    {
        if ((bool)Get("IsActive")) Call("Exit");
        int gained = Gold - goldBefore;
        if (gained > 0) inventory.GetType().GetMethod("TrySpendGold").Invoke(inventory, new object[] { gained });
        if (hadBest) PlayerPrefs.SetInt(BestKey, bestBefore); else PlayerPrefs.DeleteKey(BestKey);
        SetRaid(false);
        UnityEngine.Object.Destroy(courtGo); UnityEngine.Object.Destroy(player);
        if (inventoryGo != null)
        {
            // The inventory singleton does not clear Instance when destroyed; later tests check it as a plain object.
            UnityEngine.Object.DestroyImmediate(inventoryGo);
            inventory.GetType().GetProperty("Instance").GetSetMethod(true).Invoke(null, new object[] { null });
        }
    }

    static void SetRaid(bool running) =>
        T("IUHCampus.Guardian.SkyRaid.IUHSkyRaidDirector").GetProperty("AnyRunning", BindingFlags.Static | BindingFlags.Public)
            .GetSetMethod(true).Invoke(null, new object[] { running });

    bool Start() => (bool)courtType.GetMethod("TryStart").Invoke(court, new object[] { player.transform });
    void LockAt(float t) => Call("LockAt", t);
    string Phase => Get("CurrentPhase").ToString();

    IEnumerator Shoot(float dir, float pow)
    {
        LockAt(dir); yield return null;
        LockAt(pow);
        while (Phase == "Flight") yield return null;
    }

    [UnityTest] public IEnumerator GreenGreen_Scores_AndTheControllerIsOffWhilePlaying()
    {
        Assert.IsTrue(Start());
        Assert.IsFalse(((Behaviour)tpc).enabled, "no walking while throwing");
        Assert.IsTrue(Blocks);
        yield return Shoot(.5f, .5f);
        Assert.AreEqual(1, Get("Made"));
        Assert.AreEqual(2, Get("Ball"));
        Assert.AreEqual(ShotOutcome.Score, Get("LastOutcome"));
    }

    [UnityTest] public IEnumerator OrangeAndRed_DoNotScore()
    {
        Start();
        yield return Shoot(.38f, .5f);
        Assert.AreEqual(ShotOutcome.RimOut, Get("LastOutcome"));
        yield return Shoot(.5f, .98f);
        Assert.AreEqual(ShotOutcome.MissLong, Get("LastOutcome"));
        Assert.AreEqual(0, Get("Made"));
    }

    // Playtest 30/11: a light bar stayed on screen after playing. The [E] prompt hid only its fill, not its border.
    [UnityTest] public IEnumerator Hud_ShowsNothing_AfterARound_AwayFromTheSpot()
    {
        Start();
        yield return null;
        Call("Exit");
        player.transform.position += new Vector3(6, 0, 0);
        yield return null; yield return null;
        var hud = (Component)courtType.GetField("m_HUD", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(court);
        var visible = new System.Collections.Generic.List<string>();
        foreach (var g in hud.GetComponentsInChildren<UnityEngine.UI.Graphic>(false))
            if (g.isActiveAndEnabled && g.color.a > 0f) visible.Add(g.transform.parent.name + "/" + g.name);
        CollectionAssert.IsEmpty(visible, "HUD pieces left on screen");
    }

    [UnityTest] public IEnumerator OneLockPerPress()
    {
        Start();
        LockAt(.5f); LockAt(.5f);   // the same Space press must not lock the power bar too
        Assert.AreEqual("Power", Phase);
        yield return null;
    }

    [UnityTest] public IEnumerator FiveBaskets_PayThirtyFiveGold_SaveTheBest_AndEnd()
    {
        Start();
        for (int i = 0; i < 5; i++) yield return Shoot(.5f, .5f);
        yield return null;
        Assert.AreEqual(35, Gold - goldBefore);
        Assert.AreEqual(5, PlayerPrefs.GetInt(BestKey, 0));
        Assert.IsFalse((bool)Get("IsActive"));
        Assert.IsTrue(((Behaviour)tpc).enabled, "walking again after the round");
    }

    [UnityTest] public IEnumerator Exit_RestoresMovement_AndBlocksExplorationInputOnTheExitFrame()
    {
        Start();
        yield return null;
        Call("Exit");
        Assert.IsTrue(((Behaviour)tpc).enabled);
        Assert.IsTrue(Blocks, "the Esc that closed the minigame must not also free the cursor");
        yield return null;
        Assert.IsFalse(Blocks);
        Assert.AreEqual(goldBefore, Gold, "no reward when leaving early");
    }

    [UnityTest] public IEnumerator CannotStart_DuringRaid_OrAwayFromTheSpot()
    {
        SetRaid(true);
        Assert.IsFalse(Start(), "sky raid running");
        SetRaid(false);
        player.transform.position += new Vector3(5, 0, 0);
        Assert.IsFalse(Start(), "away from the throw spot");
        yield return null;
    }

    [UnityTest] public IEnumerator RaidStarting_EndsTheSession()
    {
        Start();
        SetRaid(true);
        yield return null; yield return null;
        Assert.IsFalse((bool)Get("IsActive"));
        Assert.IsTrue(((Behaviour)tpc).enabled);
    }
}
