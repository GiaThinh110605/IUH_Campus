#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

// Assembly-CSharp cannot be referenced by an asmdef, so the swapper is driven through reflection.
public sealed class OutfitSwapTests
{
    const string Default = "Assets/IUH_Campus/Prefabs/Player/PF_Student_VRoid.prefab";
    const string Shop1 = "Assets/IUH_Campus/Prefabs/Player/PF_Student_Outfit_Shop1.prefab";
    GameObject player;

    static Type Find(string n) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(n)).First(t => t != null);
    static GameObject Load(string p) => AssetDatabase.LoadAssetAtPath<GameObject>(p);
    static void Apply(GameObject target, GameObject prefab) =>
        Find("IUHCampus.Guardian.Wardrobe.IUHOutfitSwapper").GetMethod("Apply").Invoke(null, new object[] { target, prefab });
    static Mesh BodyMesh(GameObject g) => g.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == "Body").sharedMesh;

    [SetUp] public void SetUp()
    {
        player = UnityEngine.Object.Instantiate(Load(Default), new Vector3(30000, 0, 30000), Quaternion.identity);
        new GameObject("PlayerCameraRoot").transform.SetParent(player.transform, false);
        player.AddComponent<CharacterController>();
        player.AddComponent(Find("IUHCampus.Guardian.Visual.IUHVisualFeetGrounder"));
    }

    [TearDown] public void TearDown() => UnityEngine.Object.Destroy(player);

    [UnityTest] public IEnumerator Apply_ReplacesTheModel_AndKeepsTheRest()
    {
        var stale = new System.Collections.Generic.List<string>();
        Application.LogCallback watch = (m, st, t) => { if (m.Contains("does not exist on load")) stale.Add(m); };
        Application.logMessageReceived += watch;
        try { yield return Run(); }
        finally { Application.logMessageReceived -= watch; }
        Assert.That(stale, Is.Empty, "spring bones must be rebuilt from the new model, not the old one");
    }

    IEnumerator Run()
    {
        yield return null;
        var shop = Load(Shop1);
        Apply(player, shop);
        yield return null;
        yield return null;

        Assert.That(BodyMesh(player), Is.SameAs(BodyMesh(shop)));
        Assert.That(player.GetComponentsInChildren<Transform>(true).Count(t => t.name == "Body"), Is.EqualTo(1));
        Assert.That(player.GetComponentsInChildren<Transform>(true).Count(t => t.name == "Root" && t.parent == player.transform), Is.EqualTo(1));
        Assert.That(player.transform.Find("PlayerCameraRoot"), Is.Not.Null);
        var animator = player.GetComponent<Animator>();
        Assert.That(animator.avatar, Is.SameAs(shop.GetComponent<Animator>().avatar));
        var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        Assert.That(hips != null && hips.IsChildOf(player.transform), Is.True);
        var vrm = Find("UniVRM10.Vrm10Instance");
        Assert.That(vrm.GetField("Vrm").GetValue(player.GetComponent(vrm)), Is.SameAs(vrm.GetField("Vrm").GetValue(shop.GetComponent(vrm))));

        var grounder = player.GetComponent(Find("IUHCampus.Guardian.Visual.IUHVisualFeetGrounder"));
        var bones = (Transform[])grounder.GetType().GetField("bones", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(grounder);
        Assert.That(bones.Length > 0 && bones.All(b => b != null && b.IsChildOf(player.transform)), Is.True, "grounder must follow the new skeleton");

        Apply(player, Load(Default));
        yield return null;
        Assert.That(BodyMesh(player), Is.SameAs(BodyMesh(Load(Default))));
        Assert.That(player.GetComponentsInChildren<Transform>(true).Count(t => t.name == "Body"), Is.EqualTo(1));
    }
}
#endif
