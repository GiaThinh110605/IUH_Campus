#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using IUHCampus.Guardian;
using StarterAssets;

namespace IUHCampus.Editor
{
    public static class IUHDroneSceneSetup
    {
        private const string AllyDroneModelPath = "Assets/IUH_Campus/ThirdParty/Quaternius/UltimateSpaceKit/SkyRaid_Ally.glb";
        private const string VisualNodeName = "Drone_YellowAlly_Model";
        private const float CompanionTargetMaxSpan = 0.72f;

        [MenuItem("IUH Campus/Swap Guardian Drone to Yellow Ally Model")]
        public static void SwapVisualToYellowAllyDrone()
        {
            var scene = SceneManager.GetActiveScene();
            GameObject droneRoot = FindInScene(scene, "IUH_GUARDIAN_DRONE");
            if (droneRoot == null)
            {
                Debug.LogError("[IUH Drone] IUH_GUARDIAN_DRONE not found in active scene.");
                return;
            }

            var allyAsset = AssetDatabase.LoadAssetAtPath<GameObject>(AllyDroneModelPath);
            if (allyAsset == null)
            {
                Debug.LogError($"[IUH Drone] Missing yellow ally drone model at {AllyDroneModelPath}");
                return;
            }

            Undo.RecordObject(droneRoot, "Swap Guardian Drone Visual");
            droneRoot.SetActive(true);

            // Preserve functional children: Drone_FPV_Camera, Drone_TPP_Camera, Inspection_Spotlight
            Transform fpvCamTr = FindDeep(droneRoot.transform, "Drone_FPV_Camera");
            if (fpvCamTr != null)
            {
                Undo.SetTransformParent(fpvCamTr, droneRoot.transform, "Reparent FPV Camera");
                fpvCamTr.localPosition = new Vector3(0f, 0.05f, 0.55f);
                fpvCamTr.localRotation = Quaternion.identity;
                fpvCamTr.localScale = Vector3.one;
            }

            Transform tppCamTr = FindDeep(droneRoot.transform, "Drone_TPP_Camera");
            Transform spotTr = FindDeep(droneRoot.transform, "Inspection_Spotlight");

            var toRemove = new List<GameObject>();
            for (int i = 0; i < droneRoot.transform.childCount; i++)
            {
                Transform child = droneRoot.transform.GetChild(i);
                if (child == fpvCamTr || child == tppCamTr || child == spotTr) continue;
                toRemove.Add(child.gameObject);
            }
            foreach (var go in toRemove)
            {
                Undo.DestroyObjectImmediate(go);
            }

            GameObject visual = AttachYellowAllyVisual(droneRoot.transform, allyAsset);

            // Position cleanly beside the student in the scene
            GameObject student = FindInScene(scene, "Campus Student");
            if (student != null)
            {
                droneRoot.transform.position = student.transform.position
                    + student.transform.right * 1.4f
                    + Vector3.up * 2.2f
                    + student.transform.forward * -1.2f;
                droneRoot.transform.rotation = student.transform.rotation;
            }

            var controller = droneRoot.GetComponent<IUHGuardianDroneController>();
            if (controller != null)
            {
                var so = new SerializedObject(controller);
                if (fpvCamTr != null) so.FindProperty("m_FPVCamera").objectReferenceValue = fpvCamTr.GetComponent<Camera>();
                if (tppCamTr != null) so.FindProperty("m_TPPCamera").objectReferenceValue = tppCamTr.GetComponent<Camera>();
                if (spotTr != null) so.FindProperty("m_Spotlight").objectReferenceValue = spotTr.GetComponent<Light>();
                so.FindProperty("m_NeonCargoBox").objectReferenceValue = null;
                so.FindProperty("m_NeonBoxRenderer").objectReferenceValue = null;
                so.FindProperty("m_Rotors").ClearArray();

                if (student != null)
                {
                    so.FindProperty("m_PlayerTransform").objectReferenceValue = student.transform;
                    var tpc = student.GetComponent<ThirdPersonController>();
                    if (tpc != null) so.FindProperty("m_ThirdPersonController").objectReferenceValue = tpc;
                    var inp = student.GetComponent<StarterAssetsInputs>();
                    if (inp != null) so.FindProperty("m_StarterInputs").objectReferenceValue = inp;
                }
                so.ApplyModifiedProperties();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Bounds finalBounds = CalculateRendererBounds(visual);
            Debug.Log($"<color=yellow>[IUH Drone]</color> Swapped IUH_GUARDIAN_DRONE to Yellow Ally model ({AllyDroneModelPath}). " +
                      $"LocalScale={visual.transform.localScale:F3}, LocalPos={visual.transform.localPosition:F3}, WorldBoundsSize={finalBounds.size:F3}");
            Selection.activeGameObject = droneRoot;
        }

        [MenuItem("IUH Campus/Setup Guardian Drone System")]
        public static void SetupDroneInScene()
        {
            var existing = FindInScene(SceneManager.GetActiveScene(), "IUH_GUARDIAN_DRONE");
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing);
            }

            var allyAsset = AssetDatabase.LoadAssetAtPath<GameObject>(AllyDroneModelPath);
            if (allyAsset == null)
            {
                Debug.LogError($"[IUH Drone] Missing yellow ally drone model at {AllyDroneModelPath}");
                return;
            }

            GameObject droneRoot = new GameObject("IUH_GUARDIAN_DRONE");
            Undo.RegisterCreatedObjectUndo(droneRoot, "Create Guardian Drone");

            var student = GameObject.Find("Campus Student");
            Vector3 spawnPos = student != null
                ? student.transform.position + student.transform.right * 1.4f + Vector3.up * 2.2f + student.transform.forward * -1.2f
                : new Vector3(0f, 3f, 0f);
            droneRoot.transform.position = spawnPos;
            if (student != null) droneRoot.transform.rotation = student.transform.rotation;

            var droneController = droneRoot.AddComponent<IUHGuardianDroneController>();

            AttachYellowAllyVisual(droneRoot.transform, allyAsset);

            // FPV Cam
            GameObject fpvCamObj = new GameObject("Drone_FPV_Camera");
            fpvCamObj.transform.SetParent(droneRoot.transform, false);
            fpvCamObj.transform.localPosition = new Vector3(0f, 0.05f, 0.55f);
            Camera fpvCam = fpvCamObj.AddComponent<Camera>();
            fpvCam.nearClipPlane = 0.05f;
            fpvCam.fieldOfView = 75f;
            fpvCam.enabled = false;

            // TPP Cam
            GameObject tppCamObj = new GameObject("Drone_TPP_Camera");
            tppCamObj.transform.SetParent(droneRoot.transform, false);
            tppCamObj.transform.localPosition = new Vector3(0f, 1.4f, -3.5f);
            tppCamObj.transform.localRotation = Quaternion.Euler(15f, 0f, 0f);
            Camera tppCam = tppCamObj.AddComponent<Camera>();
            tppCam.nearClipPlane = 0.1f;
            tppCam.fieldOfView = 65f;
            tppCam.enabled = false;

            // Spotlight
            GameObject spotObj = new GameObject("Inspection_Spotlight");
            spotObj.transform.SetParent(droneRoot.transform, false);
            spotObj.transform.localPosition = new Vector3(0f, -0.1f, 0.25f);
            spotObj.transform.localRotation = Quaternion.Euler(35f, 0f, 0f);
            Light spotLight = spotObj.AddComponent<Light>();
            spotLight.type = LightType.Spot;
            spotLight.color = new Color(0.85f, 0.95f, 1f);
            spotLight.intensity = 2.5f;
            spotLight.range = 45f;
            spotLight.spotAngle = 60f;

            // Setup Drone HUD Canvas
            IUHDroneHUD hud = CreateDroneHUDCanvas(droneRoot);

            // Serialized properties
            SerializedObject so = new SerializedObject(droneController);
            so.FindProperty("m_FPVCamera").objectReferenceValue = fpvCam;
            so.FindProperty("m_TPPCamera").objectReferenceValue = tppCam;
            so.FindProperty("m_Spotlight").objectReferenceValue = spotLight;
            so.FindProperty("m_NeonCargoBox").objectReferenceValue = null;
            so.FindProperty("m_NeonBoxRenderer").objectReferenceValue = null;
            so.FindProperty("m_DroneHUD").objectReferenceValue = hud;
            so.FindProperty("m_Rotors").ClearArray();

            if (student != null)
            {
                so.FindProperty("m_PlayerTransform").objectReferenceValue = student.transform;
                var tpc = student.GetComponent<ThirdPersonController>();
                if (tpc != null) so.FindProperty("m_ThirdPersonController").objectReferenceValue = tpc;
                var inp = student.GetComponent<StarterAssetsInputs>();
                if (inp != null) so.FindProperty("m_StarterInputs").objectReferenceValue = inp;
            }
            so.ApplyModifiedProperties();

            Debug.Log("<color=cyan>[IUH Drone]</color> Guardian Drone setup completed with Yellow Ally model!");
            Selection.activeGameObject = droneRoot;
        }

        private static GameObject AttachYellowAllyVisual(Transform parent, GameObject allyAsset)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(allyAsset, parent);
            instance.name = VisualNodeName;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            // Remove colliders and place on Ignore Raycast so follow camera and aim rays never collide with the drone
            int ignoreRaycast = LayerMask.NameToLayer("Ignore Raycast");
            foreach (var col in instance.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(col);
            }
            foreach (var tr in instance.GetComponentsInChildren<Transform>(true))
            {
                tr.gameObject.layer = ignoreRaycast;
            }

            // Normalize scale to a comfortable companion drone span (~1.05 m) and center around pivot
            Bounds rawBounds = CalculateRendererBounds(instance);
            float maxSpan = Mathf.Max(rawBounds.size.x, rawBounds.size.z);
            float uniformScale = maxSpan > 0.001f ? CompanionTargetMaxSpan / maxSpan : 0.25f;
            instance.transform.localScale = Vector3.one * uniformScale;

            Bounds scaledBounds = CalculateRendererBounds(instance);
            Vector3 worldOffset = parent.position - scaledBounds.center;
            instance.transform.position += worldOffset;

            Undo.RegisterCreatedObjectUndo(instance, "Attach Yellow Ally Drone Visual");
            return instance;
        }

        private static Bounds CalculateRendererBounds(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(root.transform.position, Vector3.one);
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        private static GameObject FindInScene(Scene scene, string objName)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == objName) return root;
                Transform deep = FindDeep(root.transform, objName);
                if (deep != null) return deep.gameObject;
            }
            return null;
        }

        private static Transform FindDeep(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (c.name == name) return c;
                Transform found = FindDeep(c, name);
                if (found != null) return found;
            }
            return null;
        }

        private static IUHDroneHUD CreateDroneHUDCanvas(GameObject droneRoot)
        {
            var oldHUD = GameObject.Find("IUH_DRONE_HUD_CANVAS");
            if (oldHUD != null) Undo.DestroyObjectImmediate(oldHUD);

            GameObject hudObj = new GameObject("IUH_DRONE_HUD_CANVAS");
            Canvas canvas = hudObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;

            CanvasScaler scaler = hudObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            hudObj.AddComponent<GraphicRaycaster>();
            IUHDroneHUD droneHUD = hudObj.AddComponent<IUHDroneHUD>();

            GameObject tintObj = new GameObject("VisionTint");
            tintObj.transform.SetParent(hudObj.transform, false);
            Image tintImg = tintObj.AddComponent<Image>();
            tintImg.color = new Color(0, 0, 0, 0);
            RectTransform tintRT = tintImg.rectTransform;
            tintRT.anchorMin = Vector2.zero;
            tintRT.anchorMax = Vector2.one;
            tintRT.sizeDelta = Vector2.zero;

            GameObject flashObj = new GameObject("FlashOverlay");
            flashObj.transform.SetParent(hudObj.transform, false);
            Image flashImg = flashObj.AddComponent<Image>();
            flashImg.color = new Color(1, 1, 1, 0);
            flashImg.raycastTarget = false;
            RectTransform flashRT = flashImg.rectTransform;
            flashRT.anchorMin = Vector2.zero;
            flashRT.anchorMax = Vector2.one;
            flashRT.sizeDelta = Vector2.zero;

            // Top Telemetry Bar
            GameObject topBar = new GameObject("TopTelemetryBar");
            topBar.transform.SetParent(hudObj.transform, false);
            Image topBarBg = topBar.AddComponent<Image>();
            topBarBg.color = new Color(0.04f, 0.08f, 0.15f, 0.75f);
            RectTransform topBarRT = topBarBg.rectTransform;
            topBarRT.anchorMin = new Vector2(0f, 1f);
            topBarRT.anchorMax = new Vector2(1f, 1f);
            topBarRT.pivot = new Vector2(0.5f, 1f);
            topBarRT.anchoredPosition = Vector2.zero;
            topBarRT.sizeDelta = new Vector2(0, 60);

            Text altText = CreateText(topBar.transform, "AltText", "ALT: 0.0 m", 22, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(40, 0), new Vector2(200, 50));
            altText.color = Color.cyan;

            Text spdText = CreateText(topBar.transform, "SpdText", "SPD: 0.0 km/h", 22, TextAnchor.MiddleLeft, new Vector2(0.25f, 0.5f), new Vector2(0, 0), new Vector2(200, 50));
            spdText.color = Color.white;

            Text batText = CreateText(topBar.transform, "BatText", "BAT: 100%", 22, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(180, 50));
            batText.color = Color.cyan;

            Text cmpText = CreateText(topBar.transform, "CompassText", "N 0°", 22, TextAnchor.MiddleRight, new Vector2(0.75f, 0.5f), Vector2.zero, new Vector2(180, 50));
            cmpText.color = Color.yellow;

            Text visionText = CreateText(topBar.transform, "VisionText", "MẮT THẦN: [BÌNH THƯỜNG]", 20, TextAnchor.MiddleRight, new Vector2(1f, 0.5f), new Vector2(-40, 0), new Vector2(280, 50));
            visionText.color = Color.white;

            // Cinematic Status Banner (Center top)
            Text cineText = CreateText(hudObj.transform, "CinematicStatusText", "🎬 FLYCAM 360° ĐANG QUAY: 50%", 26, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.88f), Vector2.zero, new Vector2(700, 60));
            cineText.color = Color.yellow;
            cineText.fontStyle = FontStyle.Bold;
            cineText.gameObject.SetActive(false);

            // Center Crosshair
            GameObject crosshair = new GameObject("CenterCrosshair");
            crosshair.transform.SetParent(hudObj.transform, false);
            RectTransform chRT = crosshair.AddComponent<RectTransform>();
            chRT.anchorMin = new Vector2(0.5f, 0.5f);
            chRT.anchorMax = new Vector2(0.5f, 0.5f);
            chRT.anchoredPosition = Vector2.zero;
            chRT.sizeDelta = new Vector2(90, 90);
            Image chImg = crosshair.AddComponent<Image>();
            chImg.color = new Color(0.2f, 0.9f, 1f, 0.5f);

            Text targetText = CreateText(hudObj.transform, "TargetInfoText", "QUÉT TRINH SÁT: [KHÔNG CÓ MỤC TIÊU]", 22, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.42f), Vector2.zero, new Vector2(600, 40));

            // Controls Guide at bottom
            GameObject botBar = new GameObject("BottomGuideBar");
            botBar.transform.SetParent(hudObj.transform, false);
            Image botBarBg = botBar.AddComponent<Image>();
            botBarBg.color = new Color(0.04f, 0.08f, 0.15f, 0.85f);
            RectTransform botBarRT = botBarBg.rectTransform;
            botBarRT.anchorMin = new Vector2(0f, 0f);
            botBarRT.anchorMax = new Vector2(1f, 0f);
            botBarRT.pivot = new Vector2(0.5f, 0f);
            botBarRT.anchoredPosition = Vector2.zero;
            botBarRT.sizeDelta = new Vector2(0, 55);

            Text guideText = CreateText(botBar.transform, "GuideText",
                "[W/A/S/D] Bay  |  [Space/Ctrl] Cao độ  |  [G] Tiếp tế Nano  |  [B] Bom EMP  |  [Z/X] Flycam  |  [F] Chụp ảnh  |  [U] Về Sinh viên",
                18, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 50));
            guideText.color = new Color(0.85f, 0.95f, 1f);

            // Right side Action Buttons
            CreateButton(hudObj.transform, "Btn_Capture", "📸 CHỤP ẢNH [F]", new Vector2(1f, 0.5f), new Vector2(-120, 150), new Vector2(200, 50), new Color(0.15f, 0.6f, 0.95f), () => droneHUD.OnClickCapturePhoto());
            CreateButton(hudObj.transform, "Btn_Airdrop", "📦 TIẾP TẾ [G]", new Vector2(1f, 0.5f), new Vector2(-120, 90), new Vector2(200, 50), new Color(0.1f, 0.75f, 0.4f), () => droneHUD.OnClickDropSupply());
            CreateButton(hudObj.transform, "Btn_EMP", "💥 BOM EMP [B]", new Vector2(1f, 0.5f), new Vector2(-120, 30), new Vector2(200, 50), new Color(0.8f, 0.2f, 0.85f), () => droneHUD.OnClickDropEmp());
            CreateButton(hudObj.transform, "Btn_Cinematic", "🎬 FLYCAM [C]", new Vector2(1f, 0.5f), new Vector2(-120, -30), new Vector2(200, 50), new Color(0.9f, 0.6f, 0.1f), () => droneHUD.OnClickToggleCinematic());
            CreateButton(hudObj.transform, "Btn_Vision", "👁️ MẮT THẦN [T]", new Vector2(1f, 0.5f), new Vector2(-120, -90), new Vector2(200, 50), new Color(0.55f, 0.2f, 0.75f), () => droneHUD.OnClickToggleVision());
            CreateButton(hudObj.transform, "Btn_Camera", "🔄 GÓC NHÌN [V]", new Vector2(1f, 0.5f), new Vector2(-120, -150), new Vector2(200, 50), new Color(0.2f, 0.5f, 0.65f), () => droneHUD.OnClickToggleCameraView());
            CreateButton(hudObj.transform, "Btn_Exit", "🔙 THU HỒI [U]", new Vector2(1f, 0.5f), new Vector2(-120, -210), new Vector2(200, 50), new Color(0.8f, 0.25f, 0.2f), () => droneHUD.OnClickReturnToPlayer());

            // Recon Report Popup Panel
            GameObject reportPanel = new GameObject("ReconReportPanel");
            reportPanel.transform.SetParent(hudObj.transform, false);
            Image reportBg = reportPanel.AddComponent<Image>();
            reportBg.color = new Color(0.06f, 0.12f, 0.22f, 0.95f);
            RectTransform reportRT = reportBg.rectTransform;
            reportRT.anchorMin = new Vector2(0.5f, 0.5f);
            reportRT.anchorMax = new Vector2(0.5f, 0.5f);
            reportRT.anchoredPosition = new Vector2(0, 80);
            reportRT.sizeDelta = new Vector2(560, 220);

            Text reportTitle = CreateText(reportPanel.transform, "ReportTitle", "📸 BÁO CÁO TRINH SÁT DRONE", 24, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0, -20), new Vector2(500, 45));
            reportTitle.color = Color.yellow;
            reportTitle.fontStyle = FontStyle.Bold;

            Text reportDesc = CreateText(reportPanel.transform, "ReportDesc", "Nội dung báo cáo...", 19, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.45f), Vector2.zero, new Vector2(500, 110));
            reportDesc.color = Color.white;

            // Wire up SerializedObject for HUD
            SerializedObject so = new SerializedObject(droneHUD);
            so.FindProperty("m_DroneOSDCanvas").objectReferenceValue = canvas;
            so.FindProperty("m_AltitudeText").objectReferenceValue = altText;
            so.FindProperty("m_SpeedText").objectReferenceValue = spdText;
            so.FindProperty("m_BatteryText").objectReferenceValue = batText;
            so.FindProperty("m_CompassText").objectReferenceValue = cmpText;
            so.FindProperty("m_TargetInfoText").objectReferenceValue = targetText;
            so.FindProperty("m_VisionModeText").objectReferenceValue = visionText;
            so.FindProperty("m_CinematicStatusText").objectReferenceValue = cineText;
            so.FindProperty("m_VisionTintImage").objectReferenceValue = tintImg;
            so.FindProperty("m_FlashImage").objectReferenceValue = flashImg;
            so.FindProperty("m_ReportPopupPanel").objectReferenceValue = reportPanel;
            so.FindProperty("m_ReportPopupTitle").objectReferenceValue = reportTitle;
            so.FindProperty("m_ReportPopupDesc").objectReferenceValue = reportDesc;
            so.FindProperty("m_CrosshairReticle").objectReferenceValue = crosshair;
            so.FindProperty("m_StudentLaunchDroneButton").objectReferenceValue = null;
            so.ApplyModifiedProperties();

            return droneHUD;
        }

        private static Text CreateText(Transform parent, string name, string text, int fontSize, TextAnchor alignment, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.text = text;
            txt.fontSize = fontSize;
            txt.alignment = alignment;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (txt.font == null) txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            RectTransform rt = txt.rectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return txt;
        }

        private static GameObject CreateButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color bgColor, UnityEngine.Events.UnityAction onClick)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);

            Image img = btnObj.AddComponent<Image>();
            img.color = bgColor;

            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            RectTransform rt = img.rectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Text txt = CreateText(btnObj.transform, "Label", label, 18, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            txt.color = Color.white;
            txt.fontStyle = FontStyle.Bold;

            return btnObj;
        }
    }
}
#endif
