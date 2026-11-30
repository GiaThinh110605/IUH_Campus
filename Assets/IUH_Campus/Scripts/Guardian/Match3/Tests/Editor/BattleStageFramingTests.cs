using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Playtest 30/11: in the match-3 fight the monster still looked too small next to the student.
// Match3BattleStage scales every monster to m_MonsterHeight and frames the tallest fighter to fill
// m_FighterScreenHeight of the screen, feet at m_GroundScreenY.
public sealed class BattleStageFramingTests
{
    const string ScenePath = "Assets/IUH_Campus/Scenes/IUH_SharedCampus_Concept.unity";
    const float HudTop = 0.83f; // HP bars and names cover the top ~17% of the screen

    static SerializedObject Stage(Scene scene)
    {
        var stage = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Component>(true))
            .First(c => c != null && c.GetType().FullName == "IUHCampus.Guardian.Match3.Match3BattleStage");
        return new SerializedObject(stage);
    }

    [Test] public void Monster_IsBigOnScreen_StudentKeepsItsSize()
    {
        var scene = SceneManager.GetSceneByPath(ScenePath);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            var so = Stage(scene);
            float monster = so.FindProperty("m_MonsterHeight").floatValue;
            float student = so.FindProperty("m_FighterHeight").floatValue;
            float share = so.FindProperty("m_FighterScreenHeight").floatValue;
            float ground = so.FindProperty("m_GroundScreenY").floatValue;

            float tallest = Mathf.Max(monster, student);
            float monsterOnScreen = share * monster / tallest;
            float studentOnScreen = share * student / tallest;

            Assert.GreaterOrEqual(monster, 3f, "monster body height (was 2.3 m)");
            Assert.GreaterOrEqual(monsterOnScreen, 0.75f, "monster fills most of the screen height (was 0.6)");
            Assert.GreaterOrEqual(studentOnScreen, 0.45f, "the student does not shrink (was 0.47)");
            Assert.LessOrEqual(ground + monsterOnScreen, HudTop, "monster head stays below the HP bars");
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }
}
