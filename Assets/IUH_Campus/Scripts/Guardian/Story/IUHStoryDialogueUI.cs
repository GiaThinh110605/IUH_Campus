using System;
using System.Collections;
using System.Collections.Generic;
using IUHCampus.Guardian.Match3;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
namespace IUHCampus.Guardian.Story
{
    public sealed class IUHStoryDialogueUI : MonoBehaviour
    {
        static readonly Color DefaultSpeakerColor = new Color(25f / 255, 242f / 255, 1);
        RectTransform safeRoot;
        Text speakerText;
        Text body;
        Text objective;
        Text caption;
        Button dialogue;
        Button storyToggleButton;
        Text storyToggleLabel;
        Action storyToggleAction;
        GameObject minigameDrawer;
        IReadOnlyList<string> lines;
        Action finished;
        int index;
        float remaining;
        Coroutine captionRoutine;
        UnityEngine.Rect lastSafeArea;
        Vector2Int lastScreenSize;
        public bool IsBusy => lines != null;

        public static IUHStoryDialogueUI Create()
        {
            var go = new GameObject("STORY_UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            return go.AddComponent<IUHStoryDialogueUI>();
        }

        void Awake()
        {
            safeRoot = Rect("SafeArea", transform, Vector2.zero, Vector2.one);
            ApplySafeArea();
            var panel = Rect("Dialogue", safeRoot, new Vector2(.15f, .67f), new Vector2(.85f, .91f));
            panel.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .75f);
            dialogue = panel.gameObject.AddComponent<Button>();
            dialogue.onClick.AddListener(Advance);
            speakerText = Label("Speaker", panel, 34, new Vector2(.03f, .70f), new Vector2(.97f, .98f));
            speakerText.color = DefaultSpeakerColor;
            body = Label("Line", panel, 34, new Vector2(.03f, .06f), new Vector2(.97f, .70f));
            objective = Label("Objective", safeRoot, 26, new Vector2(.025f, .92f), new Vector2(.39f, .99f));
            BuildStoryToggleButton();
            caption = Label("Caption", safeRoot, 56, new Vector2(.1f, .36f), new Vector2(.9f, .64f));
            caption.alignment = TextAnchor.MiddleCenter;
            dialogue.gameObject.SetActive(false);
            caption.gameObject.SetActive(false);
        }

        void BuildStoryToggleButton()
        {
            var btnRect = Rect("StoryModeToggle", safeRoot, new Vector2(.35f, .932f), new Vector2(.51f, .984f));
            var img = btnRect.gameObject.AddComponent<Image>();
            img.color = new Color(.06f, .10f, .18f, .86f);
            storyToggleButton = btnRect.gameObject.AddComponent<Button>();
            storyToggleButton.onClick.AddListener(() => storyToggleAction?.Invoke());
            storyToggleLabel = Label("Label", btnRect, 17, Vector2.zero, Vector2.one);
            storyToggleLabel.alignment = TextAnchor.MiddleCenter;
            storyToggleLabel.color = new Color(1f, .86f, .30f);
            storyToggleLabel.text = "Bỏ qua Cốt truyện";
            btnRect.gameObject.SetActive(false);

            var mgBtnRect = Rect("MinigamesToggle", safeRoot, new Vector2(.52f, .932f), new Vector2(.65f, .984f));
            var mgImg = mgBtnRect.gameObject.AddComponent<Image>();
            mgImg.color = new Color(.08f, .24f, .42f, .88f);
            var mgBtn = mgBtnRect.gameObject.AddComponent<Button>();
            mgBtn.onClick.AddListener(() => { if (minigameDrawer != null) minigameDrawer.SetActive(!minigameDrawer.activeSelf); });
            var mgLbl = Label("Label", mgBtnRect, 17, Vector2.zero, Vector2.one);
            mgLbl.alignment = TextAnchor.MiddleCenter;
            mgLbl.color = Color.white;
            mgLbl.text = "Mini-games ▼";

            var drawer = Rect("MinigamesDrawer", safeRoot, new Vector2(.35f, .865f), new Vector2(.65f, .925f));
            drawer.gameObject.AddComponent<Image>().color = new Color(.05f, .08f, .15f, .90f);
            minigameDrawer = drawer.gameObject;
            AddWarpButton(drawer, "Bóng rổ", new Vector2(.01f, .10f), new Vector2(.245f, .90f), new Vector3(48f, 0.2f, -31.5f));
            AddWarpButton(drawer, "Gắp thú", new Vector2(.26f, .10f), new Vector2(.495f, .90f), new Vector3(28f, 0.2f, -20.6f));
            AddWarpButton(drawer, "Penalty", new Vector2(.51f, .10f), new Vector2(.745f, .90f), new Vector3(-48f, 0.2f, -33.2f));
            AddWarpButton(drawer, "Câu cá", new Vector2(.76f, .10f), new Vector2(.99f, .90f), new Vector3(7.4f, 0.2f, 10.0f));
            minigameDrawer.SetActive(false);
        }

        void AddWarpButton(Transform parent, string title, Vector2 min, Vector2 max, Vector3 destination)
        {
            var r = Rect("Warp_" + title, parent, min, max);
            r.gameObject.AddComponent<Image>().color = new Color(.14f, .42f, .68f, .95f);
            r.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            {
                ExitAllActiveMinigames();
                var student = GameObject.Find("Campus Student") ?? GameObject.FindGameObjectWithTag("Player");
                if (student != null)
                {
                    var cc = student.GetComponent<CharacterController>();
                    bool wasEnabled = cc != null && cc.enabled;
                    if (cc != null) cc.enabled = false;
                    student.transform.position = destination;
                    if (cc != null) cc.enabled = wasEnabled;
                }
                if (minigameDrawer != null) minigameDrawer.SetActive(false);
            });
            var lbl = Label("Lbl", r, 17, Vector2.zero, Vector2.one);
            lbl.alignment = TextAnchor.MiddleCenter;
            lbl.color = Color.white;
            lbl.text = title;
        }

        static void ExitAllActiveMinigames()
        {
            foreach (var b in FindObjectsByType<IUHCampus.Guardian.Basketball.IUHBasketballCourt>(FindObjectsSortMode.None))
                if (b.IsActive) b.Exit();
            foreach (var f in FindObjectsByType<IUHCampus.Guardian.FestivalBooth.IUHFestivalBooth>(FindObjectsSortMode.None))
                if (f.IsActive) f.Exit();
            foreach (var p in FindObjectsByType<IUHCampus.Guardian.PenaltyKick.IUHPenaltyPitch>(FindObjectsSortMode.None))
                if (p.IsActive) p.Exit();
            foreach (var fi in FindObjectsByType<IUHCampus.Guardian.FountainFishing.IUHFountainFishing>(FindObjectsSortMode.None))
                if (fi.IsActive) fi.Exit();
        }

        public void SetStoryToggle(bool isFreeRoam, Action onToggle)
        {
            storyToggleAction = onToggle;
            if (storyToggleButton == null || storyToggleLabel == null) return;
            storyToggleLabel.text = isFreeRoam ? "Chơi lại Cốt truyện" : "Bỏ qua Cốt truyện";
            storyToggleButton.gameObject.SetActive(true);
        }

        void ApplySafeArea()
        {
            if (Screen.width == 0 || Screen.height == 0)
                return;
            var area = Screen.safeArea;
            var size = new Vector2Int(Screen.width, Screen.height);
            if (area == lastSafeArea && size == lastScreenSize)
                return;
            lastSafeArea = area;
            lastScreenSize = size;
            safeRoot.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            safeRoot.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            safeRoot.offsetMin = Vector2.zero;
            safeRoot.offsetMax = Vector2.zero;
        }

        internal static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        internal static Text Label(string name, Transform parent, int size, Vector2 min, Vector2 max)
        {
            var text = Rect(name, parent, min, max).gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.color = Color.white;
            text.raycastTarget = false;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        internal Button CreateSkipButton(Action skip)
        {
            var rect = Rect("Skip", safeRoot, new Vector2(.78f, .32f), new Vector2(.97f, .41f));
            rect.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .8f);
            var button = rect.gameObject.AddComponent<Button>();
            button.onClick.AddListener(() => skip());
            var label = Label("Label", rect, 34, Vector2.zero, Vector2.one);
            label.text = "Bỏ qua (Esc)";
            label.alignment = TextAnchor.MiddleCenter;
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(button.gameObject);
            return button;
        }

        public void ShowLines(string speaker, IReadOnlyList<string> text, Action onFinished, Color? speakerColor = null)
        {
            lines = text;
            index = 0;
            finished = onFinished;
            speakerText.text = speaker;
            speakerText.color = speakerColor ?? DefaultSpeakerColor;
            if (lines == null || lines.Count == 0)
            {
                Finish();
                return;
            }

            dialogue.gameObject.SetActive(true);
            Display();
        }

        void Display()
        {
            body.text = lines[index];
            remaining = Mathf.Max(4, .06f * body.text.Length);
        }

        void Advance()
        {
            if (!IsBusy)
                return;
            if (++index == lines.Count)
                Finish();
            else
                Display();
        }

        void Finish()
        {
            lines = null;
            dialogue.gameObject.SetActive(false);
            var callback = finished;
            finished = null;
            callback?.Invoke();
        }

        void Update()
        {
            ApplySafeArea();
            UpdateObjectiveVisibility();
            if (!IsBusy)
                return;
            remaining -= Time.unscaledDeltaTime;
            bool pressed = false;
#if ENABLE_INPUT_SYSTEM
            var keyboard=Keyboard.current;
            pressed=keyboard!=null && (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            pressed=Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space);
#endif
            if (pressed || remaining <= 0)
                Advance();
        }

        public void SetObjective(string text)
        {
            objective.text = text;
            UpdateObjectiveVisibility();
        }

        void UpdateObjectiveVisibility()
        {
            var combat = Match3CombatManager.Instance;
            bool visible = !string.IsNullOrEmpty(objective.text) && (combat == null || !combat.BlocksExplorationInput);
            if (objective.gameObject.activeSelf != visible)
                objective.gameObject.SetActive(visible);
        }

        public void ShowCaption(string text, float seconds)
        {
            if (captionRoutine != null)
                StopCoroutine(captionRoutine);
            captionRoutine = StartCoroutine(Caption(text, seconds));
        }

        IEnumerator Caption(string text, float seconds)
        {
            caption.text = text;
            caption.gameObject.SetActive(true);
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                caption.color = new Color(1, 1, 1, Mathf.Clamp01(seconds - t));
                yield return null;
            }

            caption.gameObject.SetActive(false);
            captionRoutine = null;
        }
    }
}
