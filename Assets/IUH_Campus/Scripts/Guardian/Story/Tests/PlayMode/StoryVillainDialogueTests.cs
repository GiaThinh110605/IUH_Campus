using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class StoryVillainDialogueTests
{
    [UnityTest]
    public IEnumerator SayVillain_EmptyArray_DoesNotMakeUiBusy()
    {
        var directorType = Type.GetType("IUHCampus.Guardian.Story.IUHStoryDirector, Assembly-CSharp", true);
        var uiType = Type.GetType("IUHCampus.Guardian.Story.IUHStoryDialogueUI, Assembly-CSharp", true);
        var scriptType = Type.GetType("IUHCampus.Guardian.Story.IUHStoryScript, IUHCampus.Guardian.Story.Data", true);

        var ui = uiType.GetMethod("Create", BindingFlags.Public | BindingFlags.Static).Invoke(null, null) as Component;
        var directorGo = new GameObject("StoryVillainDialogueTestDirector");
        directorGo.SetActive(false);
        var director = directorGo.AddComponent(directorType);
        var script = ScriptableObject.CreateInstance(scriptType);

        try
        {
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            directorType.GetField("ui", flags).SetValue(director, ui);
            directorType.GetField("m_StoryScript", flags).SetValue(director, script);

            var sayVillain = directorType.GetMethod("SayVillain", flags);
            Assert.IsNotNull(sayVillain);

            var routine = (IEnumerator)sayVillain.Invoke(director, new object[] { Array.Empty<string>() });
            Assert.IsFalse(routine.MoveNext());

            var isBusy = (bool)uiType.GetProperty("IsBusy").GetValue(ui);
            Assert.IsFalse(isBusy);
            yield return null;
        }
        finally
        {
            if (ui != null) UnityEngine.Object.DestroyImmediate(ui.gameObject);
            UnityEngine.Object.DestroyImmediate(directorGo);
            UnityEngine.Object.DestroyImmediate(script);
        }
    }
}
