using System;
using System.Collections;
using IUHCampus.Guardian.Backend;
using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace IUHCampus.Guardian.Backend.PlayModeTests
{
    // Lượt 6: the player sets the backend address in game (phone → laptop on the LAN).
    public sealed class BackendSettingsPanelTests
    {
        private Type panelType;
        private GameObject canvas;
        private Component panel;
        private string savedUrl;
        private bool hadUrl;

        [SetUp] public void SetUp()
        {
            hadUrl = PlayerPrefs.HasKey(GuardianBackendConfig.UrlPreference);
            savedUrl = PlayerPrefs.GetString(GuardianBackendConfig.UrlPreference);
            GuardianBackendConfig.ResetBaseUrl();
            panelType = Type.GetType("IUHCampus.Guardian.IUHBackendSettingsPanel, Assembly-CSharp", true);
            canvas = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
            panel = (Component)panelType.GetMethod("Create").Invoke(null, new object[] { canvas.transform, null });
        }

        [TearDown] public void TearDown()
        {
            Object.Destroy(canvas);
            if (hadUrl) PlayerPrefs.SetString(GuardianBackendConfig.UrlPreference, savedUrl);
            else PlayerPrefs.DeleteKey(GuardianBackendConfig.UrlPreference);
            PlayerPrefs.Save();
        }

        private InputField Field => (InputField)panelType.GetProperty("Field").GetValue(panel);
        private string Message => (string)panelType.GetProperty("Message").GetValue(panel);
        private bool IsOpen => (bool)panelType.GetProperty("IsOpen").GetValue(panel);
        private void Call(string method) => panelType.GetMethod(method).Invoke(panel, null);

        [UnityTest] public IEnumerator StartsClosed_OpensAndCloses()
        {
            Assert.IsFalse(IsOpen);
            Call("Open");
            yield return null;
            Assert.IsTrue(IsOpen);
            Call("Close");
            Assert.IsFalse(IsOpen);
        }

        // Playtest 29/11: F7 opened the panel but no button could be clicked (canvas had no GraphicRaycaster).
        [UnityTest] public IEnumerator Buttons_ReceiveRealClicks()
        {
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            Call("Open");
            yield return null;
            Canvas.ForceUpdateCanvases();
            var save = canvas.transform.Find("BackendSettings/Dim/Box/Save") as RectTransform;
            Assert.IsNotNull(save);
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, save.TransformPoint(save.rect.center));
            var raycaster = canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>();
            Assert.IsNotNull(raycaster, "canvas cannot receive clicks");
            var hits = new List<RaycastResult>();
            raycaster.Raycast(new PointerEventData(null) { position = screen }, hits);
            Assert.IsTrue(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() != null, "click on 'Lưu & kiểm tra' reaches the button");
            Assert.IsNotNull(Object.FindAnyObjectByType<EventSystem>(), "an EventSystem routes the click");
        }

        [UnityTest] public IEnumerator SavesShortLanAddressAsFullUrl()
        {
            Call("Open");
            yield return null;
            Field.text = "192.0.2.7";
            Call("SaveAndCheck");
            Assert.AreEqual("http://192.0.2.7:5001", PlayerPrefs.GetString(GuardianBackendConfig.UrlPreference));
            Assert.AreEqual("http://192.0.2.7:5001", Field.text);
        }

        [UnityTest] public IEnumerator RejectsBadAddress_KeepsPreviousUrl()
        {
            GuardianBackendConfig.SetBaseUrl("http://192.0.2.8:5001");
            Call("Open");
            yield return null;
            Field.text = "not a host";
            Call("SaveAndCheck");
            Assert.AreEqual("http://192.0.2.8:5001", PlayerPrefs.GetString(GuardianBackendConfig.UrlPreference));
            StringAssert.Contains("không hợp lệ", Message);
        }

        [UnityTest] public IEnumerator Default_ClearsCustomAddress()
        {
            GuardianBackendConfig.SetBaseUrl("http://192.0.2.9:5001");
            Call("Open");
            yield return null;
            Call("ResetToDefault");
            Assert.IsFalse(GuardianBackendConfig.HasCustomUrl);
        }
    }
}
