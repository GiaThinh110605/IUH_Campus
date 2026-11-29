using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IUHCampus.Guardian.Story.Tests
{
    public class StoryScriptSceneTests
    {
        const string ScenePath = "Assets/IUH_Campus/Scenes/IUH_SharedCampus_Concept.unity";
        IUHStoryScript Script => AssetDatabase.LoadAssetAtPath<IUHStoryScript>("Assets/IUH_Campus/Data/Story/StoryScript_DemGlitch.asset");
        [Test] public void StoryScript_AllNamesExistInScene()
        {
            Assert.NotNull(Script);
            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var names = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Select(t => t.name).ToArray();
                foreach (var name in Script.checkIns.Select(c => c.checkInObjectName)
                    .Concat(Script.chapters.SelectMany(c => c.encounterObjectNames))
                    .Concat(Script.aftershockZones.SelectMany(c => c.encounterObjectNames)))
                    Assert.AreEqual(1, names.Count(n => n == name), name);
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
        [Test] public void StoryScript_ChapterIdsUniqueAndEncounterNamesUnique()
        {
            Assert.NotNull(Script);
            var ids = Script.chapters.Select(c => c.id).ToArray();
            var encounters = Script.chapters.SelectMany(c => c.encounterObjectNames).ToArray();
            Assert.AreEqual(ids.Length, ids.Distinct().Count());
            Assert.AreEqual(encounters.Length, encounters.Distinct().Count());
            foreach (var id in ids.Concat(encounters)) Assert.IsFalse(string.IsNullOrEmpty(id) || id.Contains(',') || id.Contains('|'));
        }
        [Test] public void StoryScript_MaterialsAssigned()
        {
            Assert.NotNull(Script);
            Assert.NotNull(Script.fogMaterial);
            Assert.NotNull(Script.beaconMaterial);
        }

        [Test] public void StoryScript_VillainLinesPresent()
        {
            Assert.NotNull(Script);
            Assert.IsFalse(string.IsNullOrWhiteSpace(Script.villainName));
            Assert.NotNull(Script.incidentVillainLines);
            Assert.GreaterOrEqual(Script.incidentVillainLines.Length, 1);

            var boss = Script.chapters.FirstOrDefault(c => c.id == "boss");
            Assert.NotNull(boss);
            Assert.NotNull(boss.villainLines);
            Assert.GreaterOrEqual(boss.villainLines.Length, 1);
            Assert.NotNull(boss.villainDefeatedLines);
            Assert.GreaterOrEqual(boss.villainDefeatedLines.Length, 1);
        }

        [Test] public void StoryScript_AllDialogueLinesBoundedAndNoGoldWord()
        {
            Assert.NotNull(Script);
            var allLines = (Script.prologueLines ?? System.Array.Empty<string>())
                .Concat((Script.checkIns ?? System.Array.Empty<IUHStoryScript.CheckInStep>()).SelectMany(c => c.lines ?? System.Array.Empty<string>()))
                .Concat(Script.incidentLines ?? System.Array.Empty<string>())
                .Concat(Script.incidentVillainLines ?? System.Array.Empty<string>())
                .Concat((Script.chapters ?? System.Array.Empty<IUHStoryScript.Chapter>()).SelectMany(c =>
                    (c.introLines ?? System.Array.Empty<string>())
                    .Concat(c.villainLines ?? System.Array.Empty<string>())
                    .Concat(c.villainDefeatedLines ?? System.Array.Empty<string>())
                    .Concat(c.purifiedLines ?? System.Array.Empty<string>())))
                .Concat(Script.endingLines ?? System.Array.Empty<string>())
                .Concat(new[] { Script.aftershockWarningFormat, Script.aftershockObjectiveFormat, Script.aftershockClearedLine });

            foreach (var line in allLines)
            {
                if (string.IsNullOrEmpty(line)) continue;
                Assert.LessOrEqual(line.Length, 140, $"Line too long ({line.Length}): {line}");
                Assert.IsFalse(line.Contains("Gold"), $"Line contains 'Gold': {line}");
            }
        }

        [Test] public void StoryScript_PrologueMentionsShopAndFlowerbeds()
        {
            Assert.NotNull(Script);
            Assert.NotNull(Script.prologueLines);
            Assert.IsTrue(Script.prologueLines.Any(l => l != null && l.Contains("Cửa hàng")));
            Assert.IsTrue(Script.prologueLines.Any(l => l != null && l.Contains("bồn hoa")));
        }
    }
}
