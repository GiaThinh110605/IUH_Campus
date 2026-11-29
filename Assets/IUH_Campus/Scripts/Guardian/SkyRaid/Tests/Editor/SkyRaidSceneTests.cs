using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IUHCampus.Guardian.SkyRaid.Tests
{
    public class SkyRaidSceneTests
    {
        const string ScenePath = "Assets/IUH_Campus/Scenes/IUH_SharedCampus_Concept.unity";

        static void WithScene(Action<Scene> body)
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try { body(scene); }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        static Component[] Find(Scene scene, string typeName) =>
            scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Component>(true))
                .Where(c => c != null && c.GetType().FullName == typeName).ToArray();

        [Test] public void Scene_HasDirectorWithFiveTargetsAndModels()
        {
            WithScene(scene =>
            {
                var directors = Find(scene, "IUHCampus.Guardian.SkyRaid.IUHSkyRaidDirector");
                Assert.AreEqual(1, directors.Length);
                var so = new SerializedObject(directors[0]);
                foreach (var field in new[] { "m_RaiderModel", "m_BossModel", "m_AllyModel", "m_BeaconMaterial" })
                    Assert.IsNotNull(so.FindProperty(field).objectReferenceValue, field);
                var targets = so.FindProperty("m_Targets");
                Assert.AreEqual(5, targets.arraySize);
                var ids = Enumerable.Range(0, 5).Select(i => new SerializedObject(targets.GetArrayElementAtIndex(i).objectReferenceValue)
                    .FindProperty("m_TargetId").stringValue).ToArray();
                CollectionAssert.AreEquivalent(new[] { "stage", "canteen", "fountain", "gate", "library" }, ids);
            });
        }

        [Test] public void Targets_ClearOfBuildingsAndSpreadOut()
        {
            WithScene(scene =>
            {
                Physics.SyncTransforms();
                var targets = Find(scene, "IUHCampus.Guardian.SkyRaid.IUHSkyRaidTarget");
                Assert.AreEqual(5, targets.Length);
                foreach (var t in targets)
                {
                    Vector3 p = t.transform.position;
                    var blockers = Physics.OverlapCapsule(p + Vector3.up * 1f, p + Vector3.up * 6f, 4f, ~0, QueryTriggerInteraction.Ignore)
                        .Where(c => c.bounds.size.y > 2.5f && c.bounds.max.y > 1.5f).Select(c => c.name).ToArray();
                    CollectionAssert.IsEmpty(blockers, t.name);
                }
                for (int i = 0; i < targets.Length; i++)
                    for (int j = i + 1; j < targets.Length; j++)
                    {
                        Vector3 a = targets[i].transform.position, b = targets[j].transform.position;
                        Assert.GreaterOrEqual(Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z)), 20f, $"{targets[i].name} - {targets[j].name}");
                    }
            });
        }
    }
}
