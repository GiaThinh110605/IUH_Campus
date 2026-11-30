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
        [Test] public void StoryScript_FourCheckInsIncludingCanteen()
        {
            Assert.NotNull(Script);
            CollectionAssert.AreEqual(
                new[] { "CHECKIN_SPOT_GATE", "CHECKIN_SPOT_FOUNTAIN", "CHECKIN_SPOT_CANTEEN", "CHECKIN_SPOT_FESTIVAL" },
                Script.checkIns.Select(c => c.checkInObjectName).ToArray());
        }

        // Spots and monsters must be spread out: no two check-ins within 15 m, no two monsters within 10 m,
        // and no monster within 8 m of a check-in.
        [Test] public void StoryScript_CheckInsAndMonstersAreSpreadOut()
        {
            Assert.NotNull(Script);
            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var byName = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                    .GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First().position);
                var checkIns = Script.checkIns.Select(c => c.checkInObjectName).ToArray();
                var monsters = Script.chapters.SelectMany(c => c.encounterObjectNames)
                    .Concat(Script.aftershockZones.SelectMany(z => z.encounterObjectNames)).Distinct().ToArray();
                float Flat(string a, string b) => Vector2.Distance(new Vector2(byName[a].x, byName[a].z), new Vector2(byName[b].x, byName[b].z));
                foreach (var a in checkIns)
                    foreach (var b in checkIns.Where(b => string.CompareOrdinal(a, b) < 0))
                        Assert.GreaterOrEqual(Flat(a, b), 15f, $"{a} - {b}");
                foreach (var a in monsters)
                    foreach (var b in monsters.Where(b => string.CompareOrdinal(a, b) < 0))
                        Assert.GreaterOrEqual(Flat(a, b), 10f, $"{a} - {b}");
                foreach (var a in monsters)
                    foreach (var b in checkIns)
                        Assert.GreaterOrEqual(Flat(a, b), 8f, $"{a} - {b}");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        [Test] public void CheckInSpots_HaveNoGroundRingOrGroundLight()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                foreach (var name in Script.checkIns.Select(c => c.checkInObjectName))
                {
                    var spot = scene.GetRootGameObjects().First(g => g.name == name).transform;
                    foreach (var child in new[] { "HoloRing", "SpotLight" })
                    {
                        var c = spot.Find(child);
                        Assert.IsTrue(c == null || !c.gameObject.activeSelf, $"{name}/{child} should be off");
                    }
                }
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        [Test] public void StoryBeaconMaterial_IsFaintTransparent()
        {
            var mat = Script.beaconMaterial;
            Assert.NotNull(mat);
            Assert.AreEqual("Transparent", mat.GetTag("RenderType", false));
            Assert.LessOrEqual(mat.GetColor("_BaseColor").a, 0.25f);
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
