using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 02/12: the wardrobe (R after the story) lives on one root object in the campus scene.
public sealed class WardrobeSceneTests
{
    const string ScenePath = "Assets/IUH_Campus/Scenes/IUH_SharedCampus_Concept.unity";

    [Test] public void Scene_HasOneWardrobe_WithTheCatalog()
    {
        var scene = SceneManager.GetSceneByPath(ScenePath);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            var roots = scene.GetRootGameObjects().Where(g => g.name == "WARDROBE").ToArray();
            Assert.That(roots, Has.Length.EqualTo(1));
            var wardrobe = roots[0].GetComponents<MonoBehaviour>().Single(m => m != null && m.GetType().Name == "IUHWardrobe");
            var catalog = new SerializedObject(wardrobe).FindProperty("m_Catalog").objectReferenceValue;
            Assert.That(AssetDatabase.GetAssetPath(catalog), Is.EqualTo("Assets/IUH_Campus/Data/Wardrobe/WardrobeCatalog.asset"));
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }
}
