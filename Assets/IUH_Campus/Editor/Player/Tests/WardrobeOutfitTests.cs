using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 02/12: three VRoid outfits bought in the wardrobe after the story (IUHWardrobe).
public sealed class WardrobeOutfitTests
{
    const string PlayerPrefab = "Assets/IUH_Campus/Prefabs/Player/PF_Student_VRoid.prefab";
    const string CatalogPath = "Assets/IUH_Campus/Data/Wardrobe/WardrobeCatalog.asset";
    static string OutfitPath(int n) => $"Assets/IUH_Campus/Prefabs/Player/PF_Student_Outfit_Shop{n}.prefab";

    [TestCase(1)] [TestCase(2)] [TestCase(3)]
    public void Outfit_IsAHumanoidVroidWithTunedUrpMaterials(int n)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(OutfitPath(n));
        Assert.That(prefab, Is.Not.Null, OutfitPath(n));
        var animator = prefab.GetComponent<Animator>();
        Assert.That(animator != null && animator.avatar != null && animator.avatar.isValid && animator.avatar.isHuman, Is.True);
        var renderers = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        Assert.That(renderers.Select(r => r.name).OrderBy(x => x), Is.EqualTo(new[] { "Body", "Face" }));
        int tris = renderers.Sum(r => r.sharedMesh.triangles.Length / 3);
        Assert.That(tris, Is.LessThanOrEqualTo(45000));
        Assert.That(renderers.First(r => r.name == "Body").sharedMesh.isReadable, Is.True, "feet grounder reads the Body mesh");

        var tuned = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab).GetComponentsInChildren<SkinnedMeshRenderer>(true)
            .First(r => r.name == "Body").sharedMaterial;
        foreach (var r in renderers)
            foreach (var m in r.sharedMaterials)
            {
                Assert.That(m.shader.name, Is.EqualTo("VRM10/Universal Render Pipeline/MToon10"));
                Assert.That(AssetDatabase.GetAssetPath(m), Does.EndWith(".mat").And.Contain("Materials/PlayerVRoid/Outfit_Shop" + n));
                Assert.That(m.GetFloat("_ShadingToonyFactor"), Is.EqualTo(tuned.GetFloat("_ShadingToonyFactor")).Within(1e-4));
                Assert.That(m.GetFloat("_GiEqualization"), Is.EqualTo(tuned.GetFloat("_GiEqualization")).Within(1e-4));
            }
    }

    [Test] public void Catalog_ListsTheDefaultThenThreeOutfitsWithPrices()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<ScriptableObject>(CatalogPath);
        Assert.That(catalog, Is.Not.Null, CatalogPath);
        var outfits = new SerializedObject(catalog).FindProperty("outfits");
        Assert.That(outfits.arraySize, Is.EqualTo(4));
        var ids = new[] { "default", "shop1", "shop2", "shop3" };
        var prices = new[] { 0, 80, 120, 150 };
        for (int i = 0; i < 4; i++)
        {
            var e = outfits.GetArrayElementAtIndex(i);
            Assert.That(e.FindPropertyRelative("id").stringValue, Is.EqualTo(ids[i]));
            Assert.That(e.FindPropertyRelative("price").intValue, Is.EqualTo(prices[i]));
            Assert.That(e.FindPropertyRelative("displayName").stringValue, Is.Not.Empty);
            var path = AssetDatabase.GetAssetPath(e.FindPropertyRelative("prefab").objectReferenceValue);
            Assert.That(path, Is.EqualTo(i == 0 ? PlayerPrefab : OutfitPath(i)));
        }
    }
}
