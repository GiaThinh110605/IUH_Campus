#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

// Assembly-CSharp cannot be referenced by an asmdef, so the wardrobe is driven through reflection.
public sealed class WardrobeTests
{
    const string OwnedKey = "IUH_WARDROBE_OWNED", WornKey = "IUH_WARDROBE_WORN";
    const string Catalog = "Assets/IUH_Campus/Data/Wardrobe/WardrobeCatalog.asset";
    const string Default = "Assets/IUH_Campus/Prefabs/Player/PF_Student_VRoid.prefab";
    static string Outfit(int n) => $"Assets/IUH_Campus/Prefabs/Player/PF_Student_Outfit_Shop{n}.prefab";

    Type wardrobeType;
    GameObject player, wardrobeGo, inventoryGo;
    Component wardrobe, inventory;
    Behaviour tpc;
    int goldBefore;
    string ownedBefore, wornBefore;

    static Type Find(string n) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(n)).First(t => t != null);
    object Get(string p) => wardrobeType.GetProperty(p).GetValue(wardrobe);
    object Call(string m, params object[] a) => wardrobeType.GetMethod(m).Invoke(wardrobe, a);
    int Gold => (int)inventory.GetType().GetProperty("Gold").GetValue(inventory);
    void AddGold(int g) => inventory.GetType().GetMethod("AddGold").Invoke(inventory, new object[] { g });
    void Spend(int g) => inventory.GetType().GetMethod("TrySpendGold").Invoke(inventory, new object[] { g });
    bool Blocks => (bool)wardrobeType.GetProperty("BlocksExplorationInput").GetValue(null);
    static void SetStory(bool? done) => Find("IUHCampus.Guardian.Wardrobe.IUHWardrobe").GetProperty("StoryCompleteOverride").SetValue(null, done);
    static void SetRaid(bool running) => Find("IUHCampus.Guardian.SkyRaid.IUHSkyRaidDirector").GetProperty("AnyRunning")
        .GetSetMethod(true).Invoke(null, new object[] { running });
    static Mesh BodyOf(GameObject g) => g.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == "Body").sharedMesh;
    static GameObject Load(string p) => AssetDatabase.LoadAssetAtPath<GameObject>(p);
    static float CameraDistance => (float)Find("IUHCampus.Core.IUHCameraZoom").GetProperty("Distance").GetValue(null);

    [SetUp] public void SetUp()
    {
        wardrobeType = Find("IUHCampus.Guardian.Wardrobe.IUHWardrobe");
        ownedBefore = PlayerPrefs.HasKey(OwnedKey) ? PlayerPrefs.GetString(OwnedKey) : null;
        wornBefore = PlayerPrefs.HasKey(WornKey) ? PlayerPrefs.GetString(WornKey) : null;
        PlayerPrefs.DeleteKey(OwnedKey);
        PlayerPrefs.DeleteKey(WornKey);

        var invType = Find("IUHCampus.Guardian.IUHGuardianInventory");
        inventory = (Component)invType.GetProperty("Instance").GetValue(null);
        if (inventory == null) { inventoryGo = new GameObject("TestInventory"); inventory = inventoryGo.AddComponent(invType); }
        goldBefore = Gold;

        // Inactive so the controller never runs; the wardrobe only toggles its enabled flag.
        player = UnityEngine.Object.Instantiate(Load(Default), new Vector3(30000, 0, 30000), Quaternion.identity);
        player.SetActive(false);
        tpc = (Behaviour)player.AddComponent(Find("StarterAssets.ThirdPersonController"));
        tpc.enabled = true;
        SetStory(true);
    }

    void MakeWardrobe()
    {
        wardrobeGo = new GameObject("TestWardrobe");
        wardrobe = wardrobeGo.AddComponent(wardrobeType);
        Call("Configure", AssetDatabase.LoadAssetAtPath<ScriptableObject>(Catalog), player.transform);
    }

    [TearDown] public void TearDown()
    {
        if (wardrobe != null && (bool)Get("IsOpen")) Call("Close");
        SetStory(null);
        SetRaid(false);
        UnityEngine.Object.Destroy(wardrobeGo);
        UnityEngine.Object.Destroy(player);
        int delta = Gold - goldBefore;
        if (delta > 0) Spend(delta); else if (delta < 0) AddGold(-delta);
        if (inventoryGo != null)
        {
            UnityEngine.Object.Destroy(inventoryGo);
            inventory.GetType().GetProperty("Instance").GetSetMethod(true)?.Invoke(null, new object[] { null });
        }
        if (ownedBefore != null) PlayerPrefs.SetString(OwnedKey, ownedBefore); else PlayerPrefs.DeleteKey(OwnedKey);
        if (wornBefore != null) PlayerPrefs.SetString(WornKey, wornBefore); else PlayerPrefs.DeleteKey(WornKey);
    }

    [UnityTest] public IEnumerator Locked_UntilTheStoryIsComplete()
    {
        MakeWardrobe();
        yield return null;
        SetStory(false);
        Assert.That((bool)Call("TryOpen"), Is.False);
        Assert.That((bool)Get("IsOpen"), Is.False);
        Assert.That((string)Get("Message"), Does.Contain("Hoàn thành cốt truyện"));
        Assert.That(tpc.enabled, Is.True);
    }

    [UnityTest] public IEnumerator Open_FreezesThePlayer_AndPreviewsWithNext()
    {
        MakeWardrobe();
        yield return null;
        Assert.That((bool)Call("TryOpen"), Is.True);
        Assert.That(CameraDistance, Is.EqualTo(4.4f).Within(1e-4), "closer framing while choosing");
        Assert.That(tpc.enabled, Is.False);
        Assert.That(Blocks, Is.True);
        Assert.That((int)Get("Index"), Is.EqualTo(0));
        Call("Next");
        Assert.That((int)Get("Index"), Is.EqualTo(1));
        Assert.That(BodyOf(player), Is.SameAs(BodyOf(Load(Outfit(1)))));
        Call("Prev"); Call("Prev");
        Assert.That((int)Get("Index"), Is.EqualTo(3), "wraps around");
        Assert.That(BodyOf(player), Is.SameAs(BodyOf(Load(Outfit(3)))));
    }

    [UnityTest] public IEnumerator Confirm_BuysWithGold_WearsAndSaves()
    {
        MakeWardrobe();
        yield return null;
        if (Gold < 80) AddGold(80 - Gold);
        int gold = Gold;
        Call("TryOpen");
        Call("Next");
        Call("Confirm");
        Assert.That(Gold, Is.EqualTo(gold - 80));
        Assert.That(PlayerPrefs.GetString(WornKey), Is.EqualTo("shop1"));
        Assert.That(PlayerPrefs.GetString(OwnedKey).Split(','), Does.Contain("shop1"));
        Call("Confirm");
        Assert.That(Gold, Is.EqualTo(gold - 80), "already worn: no second charge");
        Call("Close");
        Assert.That(BodyOf(player), Is.SameAs(BodyOf(Load(Outfit(1)))), "keeps the bought outfit on");
    }

    [UnityTest] public IEnumerator Confirm_WithoutEnoughGold_DoesNothing()
    {
        MakeWardrobe();
        yield return null;
        Spend(Gold);
        AddGold(79);
        Call("TryOpen");
        Call("Next");
        Call("Confirm");
        Assert.That(Gold, Is.EqualTo(79));
        Assert.That(PlayerPrefs.GetString(OwnedKey, ""), Does.Not.Contain("shop1"));
    }

    [UnityTest] public IEnumerator Close_AfterPreviewing_RestoresTheWornOutfitAndControl()
    {
        MakeWardrobe();
        yield return null;
        float walking = CameraDistance;
        Call("TryOpen");
        Call("Next"); Call("Next");
        Call("Close");
        Assert.That(BodyOf(player), Is.SameAs(BodyOf(Load(Default))));
        Assert.That(tpc.enabled, Is.True);
        Assert.That(CameraDistance, Is.EqualTo(walking), "the saved wheel distance comes back");
        Assert.That(Blocks, Is.True, "the [Esc] that closed it must not also free the cursor this frame");
        yield return null;
        Assert.That(Blocks, Is.False);
    }

    [UnityTest] public IEnumerator Open_IsRefusedInTheAir()
    {
        MakeWardrobe();
        yield return null;
        tpc.GetType().GetField("Grounded").SetValue(tpc, false);
        Assert.That((bool)Call("TryOpen"), Is.False, "the controller would freeze the player mid-jump");
        Assert.That(tpc.enabled, Is.True);
        tpc.GetType().GetField("Grounded").SetValue(tpc, true);
        Assert.That((bool)Call("TryOpen"), Is.True);
    }

    [UnityTest] public IEnumerator Raid_ClosesTheWardrobe()
    {
        MakeWardrobe();
        yield return null;
        Call("TryOpen");
        Call("Next");
        SetRaid(true);
        yield return null;
        Assert.That((bool)Get("IsOpen"), Is.False);
        Assert.That(BodyOf(player), Is.SameAs(BodyOf(Load(Default))));
        Assert.That((bool)Call("TryOpen"), Is.False, "cannot open during a raid");
    }

    [UnityTest] public IEnumerator Start_WearsTheSavedOutfit()
    {
        PlayerPrefs.SetString(OwnedKey, "default,shop2");
        PlayerPrefs.SetString(WornKey, "shop2");
        MakeWardrobe();
        yield return null;
        Assert.That(BodyOf(player), Is.SameAs(BodyOf(Load(Outfit(2)))));
    }
}
#endif
