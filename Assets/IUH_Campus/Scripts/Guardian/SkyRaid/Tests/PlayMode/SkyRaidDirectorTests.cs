using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using IUHCampus.Guardian.SkyRaid;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class SkyRaidDirectorTests
{
    private Type directorType, droneType, targetType, aimType;
    private MonoBehaviour director;
    private readonly List<GameObject> trash = new List<GameObject>();

    [SetUp] public void SetUp()
    {
        directorType = Type.GetType("IUHCampus.Guardian.SkyRaid.IUHSkyRaidDirector, Assembly-CSharp", true);
        droneType = Type.GetType("IUHCampus.Guardian.SkyRaid.IUHSkyRaidDrone, Assembly-CSharp", true);
        targetType = Type.GetType("IUHCampus.Guardian.SkyRaid.IUHSkyRaidTarget, Assembly-CSharp", true);
        aimType = Type.GetType("IUHCampus.Guardian.SkyRaid.IUHSkyRaidAim, Assembly-CSharp", true);

        var model = GameObject.CreatePrimitive(PrimitiveType.Cube);
        model.SetActive(false);
        trash.Add(model);
        var targets = Array.CreateInstance(targetType, 2);
        for (int i = 0; i < 2; i++)
        {
            var go = new GameObject("Target" + i);
            go.transform.position = new Vector3(i * 80f, 0f, 0f);
            trash.Add(go);
            var t = go.AddComponent(targetType);
            targetType.GetMethod("Configure").Invoke(t, new object[] { "t" + i, "Điểm " + i, 12f });
            targets.SetValue(t, i);
        }
        var host = new GameObject("SkyRaidDirectorTest");
        host.SetActive(false);
        trash.Add(host);
        director = (MonoBehaviour)host.AddComponent(directorType);
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        foreach (var f in new[] { "m_RaiderModel", "m_BossModel", "m_AllyModel" }) directorType.GetField(f, flags).SetValue(director, model);
        directorType.GetField("m_Targets", flags).SetValue(director, targets);
        directorType.GetField("PhaseDelaySeconds").SetValue(director, 0.1f);
        directorType.GetField("CanStartOverride").SetValue(director, new Func<bool>(() => true));
        host.SetActive(true);
    }

    [TearDown] public void TearDown()
    {
        foreach (var go in trash) if (go != null) UnityEngine.Object.Destroy(go);
        foreach (var d in UnityEngine.Object.FindObjectsByType(droneType, FindObjectsSortMode.None))
            UnityEngine.Object.Destroy(((Component)d).gameObject);
    }

    private SkyRaidSession Session => (SkyRaidSession)directorType.GetProperty("Session").GetValue(director);
    private Component CurrentTarget => (Component)directorType.GetProperty("CurrentTarget").GetValue(director);
    private bool TryStart() => (bool)directorType.GetMethod("TryStartRaid").Invoke(director, null);

    private List<Component> Drones(string role)
    {
        var list = new List<Component>();
        foreach (var d in UnityEngine.Object.FindObjectsByType(droneType, FindObjectsSortMode.None))
        {
            var c = (Component)d;
            if (droneType.GetProperty("Role").GetValue(c).ToString() == role && !(bool)droneType.GetProperty("IsDead").GetValue(c)) list.Add(c);
        }
        return list;
    }

    private static IEnumerator Until(Func<bool> condition, float seconds = 5f)
    {
        float deadline = Time.time + seconds;
        while (!condition() && Time.time < deadline) yield return null;
        Assert.IsTrue(condition(), "timed out");
    }

    private void Kill(Component drone) => droneType.GetMethod("TakeDamage").Invoke(drone, new object[] { 9999 });

    [UnityTest] public IEnumerator Raid_FullFlow_Victory_PaysBonusOnce()
    {
        int finished = 0;
        directorType.GetEvent("RaidFinished").AddEventHandler(director, new Action<SkyRaidSession>(_ => finished++));
        Assert.IsTrue(TryStart());
        yield return Until(() => Session.Phase == SkyRaidPhase.Raiders && Drones("Raider").Count == SkyRaidRules.RaiderCount);
        var targetA = CurrentTarget;
        Assert.AreEqual(SkyRaidRules.AllyCount, Drones("Ally").Count);
        foreach (var raider in Drones("Raider")) Kill(raider);
        yield return Until(() => Drones("Boss").Count == 1);
        Assert.AreNotEqual(targetA, CurrentTarget, "the boss attacks a different landmark");
        var boss = Drones("Boss")[0];
        Kill(boss);
        Kill(boss);
        yield return Until(() => !(bool)directorType.GetProperty("IsRunning").GetValue(director));
        Assert.AreEqual(SkyRaidPhase.Victory, Session.Phase);
        Assert.AreEqual(SkyRaidRules.DefendBonusGold, Session.BonusGold);
        Assert.AreEqual(1, finished, "raid must finish exactly once");
        yield return new WaitForSeconds(3f);
        Assert.AreEqual(0, UnityEngine.Object.FindObjectsByType(droneType, FindObjectsSortMode.None).Length, "no drone left after the raid");
    }

    [UnityTest] public IEnumerator Hud_ShowsTargetHealthAndFitsPanel()
    {
        Assert.IsTrue(TryStart());
        yield return Until(() => Session.Phase == SkyRaidPhase.Raiders && Drones("Raider").Count == SkyRaidRules.RaiderCount);
        yield return null;
        var hud = GameObject.Find("SkyRaid HUD");
        Assert.IsNotNull(hud);
        Canvas.ForceUpdateCanvases();
        foreach (var text in hud.GetComponentsInChildren<UnityEngine.UI.Text>())
        {
            if (string.IsNullOrEmpty(text.text)) continue;
            StringAssert.DoesNotContain("█", text.text);
            StringAssert.DoesNotContain("⚠", text.text);
            var rect = text.rectTransform.rect;
            var settings = text.GetGenerationSettings(new Vector2(rect.width, 0f));
            float needed = text.cachedTextGeneratorForLayout.GetPreferredHeight(text.text, settings) / text.pixelsPerUnit;
            Assert.LessOrEqual(needed, rect.height + 0.5f, "HUD text overflows its panel: " + text.text);
        }
        string all = string.Join("\n", Array.ConvertAll(hud.GetComponentsInChildren<UnityEngine.UI.Text>(), t => t.text));
        // Raiders may already have hit the landmark this frame, so check the format, not exactly 100%.
        StringAssert.IsMatch(@"Máu .+: \d{1,3}%", all);
        StringAssert.Contains("Lính", all);
    }

    [UnityTest] public IEnumerator Raid_DoesNotStart_WhenBlocked()
    {
        directorType.GetField("CanStartOverride").SetValue(director, new Func<bool>(() => false));
        Assert.IsFalse(TryStart());
        yield return null;
        Assert.AreEqual(0, UnityEngine.Object.FindObjectsByType(droneType, FindObjectsSortMode.None).Length);
    }

    [UnityTest] public IEnumerator Raid_Defeat_CleansUp()
    {
        Assert.IsTrue(TryStart());
        yield return Until(() => Session.Phase == SkyRaidPhase.Raiders);
        targetType.GetMethod("Hit").Invoke(CurrentTarget, new object[] { 999 });
        yield return Until(() => !(bool)directorType.GetProperty("IsRunning").GetValue(director));
        Assert.AreEqual(SkyRaidPhase.Defeat, Session.Phase);
        yield return new WaitForSeconds(2f);
        Assert.AreEqual(0, Drones("Raider").Count + Drones("Ally").Count + Drones("Boss").Count);
        Assert.IsNull(GameObject.Find("Story Beacon"), "guide beacon removed");
    }

    [UnityTest] public IEnumerator Abort_OnDestroy_LeavesNothing()
    {
        Assert.IsTrue(TryStart());
        yield return Until(() => Session.Phase == SkyRaidPhase.Raiders);
        UnityEngine.Object.Destroy(director.gameObject);
        yield return null;
        yield return null;
        Assert.AreEqual(0, UnityEngine.Object.FindObjectsByType(droneType, FindObjectsSortMode.None).Length);
        Assert.IsNull(GameObject.Find("Story Beacon"));
        Assert.IsFalse((bool)directorType.GetProperty("AnyRunning", BindingFlags.Static | BindingFlags.Public).GetValue(null));
    }

    // 29/11 deferred minor: an aborted raid left the schedule "active", so no raid ever came again.
    [UnityTest] public IEnumerator Abort_LetsTheScheduleRunAgain()
    {
        // Let the schedule fire the raid, the way it happens in the game.
        var schedule = directorType.GetField("m_Schedule", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(director);
        Assert.IsTrue((bool)schedule.GetType().GetMethod("Tick").Invoke(schedule, new object[] { 10000f, true }));
        Assert.IsTrue(TryStart());
        yield return Until(() => (bool)directorType.GetProperty("IsRunning").GetValue(director) && Session.Phase == SkyRaidPhase.Raiders);
        directorType.GetMethod("AbortRaid").Invoke(director, null);
        Assert.IsFalse((bool)schedule.GetType().GetProperty("IsActive").GetValue(schedule), "schedule must count down to the next raid");
    }

    // 29/11 deferred minor: during a match-3 fight the landmark kept losing health.
    [UnityTest] public IEnumerator Raid_PausesWhileMatch3Blocks()
    {
        bool blocked = false;
        directorType.GetField("PauseOverride").SetValue(director, new Func<bool>(() => blocked));
        Assert.IsTrue(TryStart());
        yield return Until(() => Session.Phase == SkyRaidPhase.Raiders && Drones("Raider").Count == SkyRaidRules.RaiderCount);
        blocked = true;
        yield return null;
        int hp = Session.TargetHp;
        yield return new WaitForSeconds(4f);
        Assert.AreEqual(hp, Session.TargetHp, "no damage while the player is in a match-3 fight");
        Assert.AreEqual(SkyRaidRules.RaiderCount, Drones("Raider").Count);
        blocked = false;
        yield return Until(() => Session.TargetHp < hp, 10f);
    }

    [UnityTest] public IEnumerator Aim_PicksTargetNearCrosshairWithinRange()
    {
        var realtimeType = Type.GetType("IUHCampus.Combat.IUHRealtimeMonsterTarget, Assembly-CSharp", true);
        var ahead = new GameObject("Ahead"); ahead.transform.position = new Vector3(0, 0, 40); trash.Add(ahead);
        var side = new GameObject("Side"); side.transform.position = new Vector3(40, 0, 5); trash.Add(side);
        var far = new GameObject("Far"); far.transform.position = new Vector3(0, 0, 200); trash.Add(far);
        var a = ahead.AddComponent(realtimeType); side.AddComponent(realtimeType); far.AddComponent(realtimeType);
        yield return null;
        var pick = aimType.GetMethod("PickTarget").Invoke(null, new object[] { Vector3.zero, Vector3.forward, 12f, 90f });
        Assert.AreEqual(a, pick);
        var none = aimType.GetMethod("PickTarget").Invoke(null, new object[] { Vector3.zero, Vector3.back, 12f, 90f });
        Assert.IsNull(none);
    }

    // Playtest 30/11: standing near a monster during a raid pulled the player into a match-3 fight.
    [Test] public void Raid_MonsterDoesNotStartMatch3()
    {
        var encounterType = Type.GetType("IUHCampus.Guardian.IUHMonsterEncounter, Assembly-CSharp", true);
        var anyRunning = directorType.GetProperty("AnyRunning", BindingFlags.Public | BindingFlags.Static);
        var go = new GameObject("RaidEncounterTest");
        go.SetActive(false);
        try
        {
            var encounter = go.AddComponent(encounterType);
            anyRunning.SetValue(null, true);
            encounterType.GetMethod("TriggerCombat").Invoke(encounter, null);
            var active = encounterType.GetField("m_IsEncounterActive", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsFalse((bool)active.GetValue(encounter), "no match-3 while drones are attacking");
        }
        finally
        {
            anyRunning.SetValue(null, false);
            UnityEngine.Object.DestroyImmediate(go);
        }
    }
}
