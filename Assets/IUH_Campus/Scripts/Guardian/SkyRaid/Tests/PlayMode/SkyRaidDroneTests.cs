using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using IUHCampus.Guardian.SkyRaid;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Assembly-CSharp cannot be referenced by an asmdef, so the drone is driven through reflection.
public sealed class SkyRaidDroneTests
{
    private Type droneType, targetType, roleType;
    private readonly List<UnityEngine.Object> trash = new List<UnityEngine.Object>();

    [SetUp] public void SetUp()
    {
        droneType = Type.GetType("IUHCampus.Guardian.SkyRaid.IUHSkyRaidDrone, Assembly-CSharp", true);
        targetType = Type.GetType("IUHCampus.Guardian.SkyRaid.IUHSkyRaidTarget, Assembly-CSharp", true);
        roleType = Type.GetType("IUHCampus.Guardian.SkyRaid.SkyRaidDroneRole, Assembly-CSharp", true);
    }

    [TearDown] public void TearDown()
    {
        foreach (var o in trash) if (o != null) UnityEngine.Object.Destroy(o);
        foreach (var d in UnityEngine.Object.FindObjectsByType(droneType, FindObjectsSortMode.None))
            UnityEngine.Object.Destroy(((Component)d).gameObject);
    }

    private GameObject Model()
    {
        var model = GameObject.CreatePrimitive(PrimitiveType.Cube);
        model.transform.localScale = new Vector3(4f, 1f, 6f);
        model.SetActive(false);
        trash.Add(model);
        return model;
    }

    private Component Target(Vector3 at)
    {
        var go = new GameObject("TestRaidTarget");
        go.transform.position = at;
        trash.Add(go);
        return go.AddComponent(targetType);
    }

    private Component Spawn(GameObject model, string role, Component target, Vector3 at) =>
        (Component)droneType.GetMethod("Spawn").Invoke(null, new object[] { model, Enum.Parse(roleType, role), target, at });

    private static IEnumerator Wait(float seconds)
    {
        float until = Time.time + seconds;
        while (Time.time < until) yield return null;
    }

    [UnityTest] public IEnumerator Raider_DamagesTargetOverTime()
    {
        var target = Target(Vector3.zero);
        var hits = new List<int>();
        targetType.GetEvent("Damaged").AddEventHandler(target, new Action<int>(hits.Add));
        Spawn(Model(), "Raider", target, new Vector3(0, 20, 20));
        yield return Wait(4f);
        Assert.GreaterOrEqual(hits.Count, 2);
        CollectionAssert.AreEqual(new[] { SkyRaidRules.RaiderShotDamage }, new HashSet<int>(hits));
    }

    [UnityTest] public IEnumerator Raider_StaysAboveMinAltitude()
    {
        var drone = Spawn(Model(), "Raider", Target(Vector3.zero), new Vector3(0, 30, 40));
        for (float t = 0; t < 3f; t += Time.deltaTime)
        {
            Assert.GreaterOrEqual(drone.transform.position.y, SkyRaidRules.MinAltitude);
            yield return null;
        }
    }

    [UnityTest] public IEnumerator Raider_FliesAboveTargetMinAltitude()
    {
        var target = Target(Vector3.zero);
        targetType.GetMethod("SetMinAltitude").Invoke(target, new object[] { 28f });
        var drone = Spawn(Model(), "Raider", target, new Vector3(0, 30, 30));
        yield return Wait(3f);
        for (float t = 0; t < 2f; t += Time.deltaTime)
        {
            Assert.GreaterOrEqual(drone.transform.position.y, 27f);
            yield return null;
        }
    }

    [UnityTest] public IEnumerator Ally_KillsRaider()
    {
        var target = Target(Vector3.zero);
        var raider = Spawn(Model(), "Raider", target, new Vector3(0, 20, 20));
        Spawn(Model(), "Ally", null, new Vector3(5, 20, 5));
        yield return null;
        droneType.GetMethod("TakeDamage").Invoke(raider, new object[] { SkyRaidRules.RaiderHp - 2 * SkyRaidRules.AllyShotDamage });
        float until = Time.time + 6f;
        while (!(bool)droneType.GetProperty("IsDead").GetValue(raider) && Time.time < until) yield return null;
        Assert.IsTrue((bool)droneType.GetProperty("IsDead").GetValue(raider), "ally should shoot the raider down");
    }

    [UnityTest] public IEnumerator Dead_Drone_HasNoActiveLaser_AndFiresDiedOnce()
    {
        var drone = Spawn(Model(), "Raider", Target(Vector3.zero), new Vector3(0, 20, 20));
        int died = 0;
        droneType.GetEvent("Died").AddEventHandler(drone, Delegate.CreateDelegate(
            droneType.GetEvent("Died").EventHandlerType, new Counter(() => died++), typeof(Counter).GetMethod("Hit").MakeGenericMethod(droneType)));
        yield return null;
        droneType.GetMethod("TakeDamage").Invoke(drone, new object[] { 999 });
        droneType.GetMethod("TakeDamage").Invoke(drone, new object[] { 999 });
        yield return null;
        Assert.AreEqual(1, died);
        foreach (var line in drone.GetComponentsInChildren<LineRenderer>(true)) Assert.IsFalse(line.enabled, "laser left on after death");
    }

    [UnityTest] public IEnumerator Boss_IsScaled1_8()
    {
        var model = Model();
        var raider = Spawn(model, "Raider", Target(Vector3.zero), new Vector3(0, 20, 20));
        var boss = Spawn(model, "Boss", Target(new Vector3(50, 0, 0)), new Vector3(50, 22, 20));
        yield return null;
        // Compare scale, not world bounds: an axis-aligned box changes with the drone's heading (flaky).
        float raiderSize = raider.transform.Find("Model").lossyScale.x;
        float bossSize = boss.transform.Find("Model").lossyScale.x;
        Assert.AreEqual(SkyRaidRules.BossScale, bossSize / raiderSize, 0.05f);
    }

    [UnityTest] public IEnumerator Raider_IsAPlayerWeaponTarget()
    {
        var drone = Spawn(Model(), "Raider", Target(Vector3.zero), new Vector3(0, 20, 20));
        yield return null;
        var realtimeType = Type.GetType("IUHCampus.Combat.IUHRealtimeMonsterTarget, Assembly-CSharp", true);
        var hitbox = drone.GetComponentInChildren(realtimeType);
        Assert.IsNotNull(hitbox, "player guns and missiles aim at IUHRealtimeMonsterTarget");
        Assert.AreEqual(SkyRaidRules.RaiderHp, realtimeType.GetProperty("MaxHp").GetValue(hitbox));
        realtimeType.GetMethod("TakeDamage").Invoke(hitbox, new object[] { 999, false });
        yield return null;
        Assert.IsTrue((bool)droneType.GetProperty("IsDead").GetValue(drone));
    }

    private sealed class Counter
    {
        private readonly Action onHit;
        public Counter(Action onHit) { this.onHit = onHit; }
        public void Hit<T>(T _) => onHit();
    }

    // 29/11 deferred minor: while flying the drone (U), the left mouse button also fired the on-foot gun.
    [Test] public void OnFootCombat_BlockedWhileFlyingTheDrone()
    {
        var combatType = Type.GetType("IUHCampus.Combat.IUHCampusCombatManager, Assembly-CSharp", true);
        var controllerType = Type.GetType("IUHCampus.Guardian.IUHGuardianDroneController, Assembly-CSharp", true);
        var combatGo = new GameObject("CombatTest"); combatGo.SetActive(false);
        var droneGo = new GameObject("DroneTest"); droneGo.SetActive(false);
        try
        {
            var combat = combatGo.AddComponent(combatType);
            var drone = droneGo.AddComponent(controllerType);
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            combatType.GetField("m_DroneController", flags).SetValue(combat, drone);
            var blocked = combatType.GetProperty("IsOnFootCombatBlocked");
            Assert.IsNotNull(blocked, "IUHCampusCombatManager.IsOnFootCombatBlocked");
            controllerType.GetField("m_IsControlled", flags).SetValue(drone, false);
            Assert.IsFalse((bool)blocked.GetValue(combat), "on foot: gun works");
            controllerType.GetField("m_IsControlled", flags).SetValue(drone, true);
            Assert.IsTrue((bool)blocked.GetValue(combat), "flying the drone: on-foot gun is off");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(combatGo);
            UnityEngine.Object.DestroyImmediate(droneGo);
        }
    }
}
