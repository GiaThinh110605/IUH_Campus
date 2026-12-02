using System.IO;
using System.Linq;
using IUHCampus.Guardian.Wardrobe;
using UnityEditor;
using UnityEngine;

/// <summary>Builds the wardrobe outfit prefabs, their tuned materials and the catalog from the VRoid files.</summary>
public static class IUHWardrobeBuilder
{
    const string VroidDir = "Assets/IUH_Campus/ThirdParty/VRoid/Player/";
    const string PlayerVrm = VroidDir + "IUH_Student_Player.vrm";
    const string PlayerPrefab = "Assets/IUH_Campus/Prefabs/Player/PF_Student_VRoid.prefab";
    const string MaterialDir = "Assets/IUH_Campus/Materials/PlayerVRoid/";
    const string CatalogPath = "Assets/IUH_Campus/Data/Wardrobe/WardrobeCatalog.asset";

    static readonly (string id, string name, int price)[] Outfits =
    {
        ("default", "Đồng phục", 0),
        ("shop1", "Áo hoodie", 80),
        ("shop2", "Vest lịch lãm", 120),
        ("shop3", "Lễ phục quý tộc", 150),
    };

    [MenuItem("IUH/Campus/Build Wardrobe Outfits")]
    public static void Build()
    {
        var prefabs = new GameObject[Outfits.Length];
        prefabs[0] = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab);
        for (int n = 1; n < Outfits.Length; n++) prefabs[n] = BuildOutfit(n);

        Directory.CreateDirectory(Path.GetDirectoryName(CatalogPath));
        var catalog = AssetDatabase.LoadAssetAtPath<IUHWardrobeCatalog>(CatalogPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<IUHWardrobeCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }
        // Keep names the user may have edited in the Inspector.
        var old = catalog.outfits ?? new IUHWardrobeCatalog.Outfit[0];
        catalog.outfits = Outfits.Select((o, i) => new IUHWardrobeCatalog.Outfit
        {
            id = o.id,
            displayName = old.FirstOrDefault(x => x.id == o.id)?.displayName is string s && s.Length > 0 ? s : o.name,
            price = o.price,
            prefab = prefabs[i],
        }).ToArray();
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        Debug.Log("[Wardrobe] built " + (Outfits.Length - 1) + " outfits");
    }

    const string ScenePath = "Assets/IUH_Campus/Scenes/IUH_SharedCampus_Concept.unity";

    /// <summary>Adds (or refreshes) the WARDROBE root object in the campus scene. Safe to run again.</summary>
    [MenuItem("IUH/Campus/Add Wardrobe")]
    public static void AddToScene()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(ScenePath);
        if (!scene.isLoaded) scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
        var root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "WARDROBE") ?? new GameObject("WARDROBE");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
        var wardrobe = root.GetComponent<IUHWardrobe>() ?? root.AddComponent<IUHWardrobe>();
        var so = new SerializedObject(wardrobe);
        so.FindProperty("m_Catalog").objectReferenceValue = AssetDatabase.LoadAssetAtPath<IUHWardrobeCatalog>(CatalogPath);
        so.ApplyModifiedPropertiesWithoutUndo();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        Debug.Log("[Wardrobe] scene object ready");
    }

    static GameObject BuildOutfit(int n)
    {
        string vrm = VroidDir + "IUH_Student_Outfit_Shop" + n + ".vrm";
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(vrm);
        if (source == null) throw new FileNotFoundException(vrm);
        var tunedPlayer = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab).GetComponentsInChildren<SkinnedMeshRenderer>(true);
        var rawPlayer = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerVrm).GetComponentsInChildren<SkinnedMeshRenderer>(true);

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
        try
        {
            foreach (var r in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var tuned = tunedPlayer.First(x => x.name == r.name).sharedMaterial;
                var raw = rawPlayer.First(x => x.name == r.name).sharedMaterial;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    mats[i] = SaveTuned(mats[i], tuned, raw, MaterialDir + "Outfit_Shop" + n + "_" + r.name + (mats.Length > 1 ? "_" + i : "") + ".mat");
                r.sharedMaterials = mats;
            }
            instance.name = "PF_Student_Outfit_Shop" + n;
            return PrefabUtility.SaveAsPrefabAsset(instance, "Assets/IUH_Campus/Prefabs/Player/" + instance.name + ".prefab");
        }
        finally { Object.DestroyImmediate(instance); }
    }

    /// <summary>A copy of the outfit's imported material with the same hand-tuning the player's material got (22/11).</summary>
    static Material SaveTuned(Material imported, Material tuned, Material raw, string path)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(imported); AssetDatabase.CreateAsset(mat, path); }
        else mat.CopyPropertiesFromMaterial(imported);
        var shader = tuned.shader;
        for (int i = 0; i < shader.GetPropertyCount(); i++)
        {
            string p = shader.GetPropertyName(i);
            switch (shader.GetPropertyType(i))
            {
                case UnityEngine.Rendering.ShaderPropertyType.Float:
                case UnityEngine.Rendering.ShaderPropertyType.Range:
                    if (!Mathf.Approximately(tuned.GetFloat(p), raw.GetFloat(p))) mat.SetFloat(p, tuned.GetFloat(p));
                    break;
                case UnityEngine.Rendering.ShaderPropertyType.Color:
                    if (tuned.GetColor(p) != raw.GetColor(p)) mat.SetColor(p, tuned.GetColor(p));
                    break;
            }
        }
        mat.renderQueue = imported.renderQueue;
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
