using System;
using System.Threading;
using IUHCampus.Guardian.Backend;
using StarterAssets;
using UnityEngine;
using UnityEngine.UI;

namespace IUHCampus.Guardian
{
    /// <summary>
    /// Lượt 6: lets the player point the game at the backend on another machine (laptop's LAN IP),
    /// so a phone build can reach Docker on the laptop. Opened with F7 or by tapping the server status line.
    /// Saving stores the address, checks /health and retries the queued events right away.
    /// </summary>
    public sealed class IUHBackendSettingsPanel : MonoBehaviour
    {
        public const KeyCode ToggleKey = KeyCode.F7;

        private GuardianBackendService m_Service;
        private GameObject m_Root;
        private InputField m_Field;
        private Text m_Message;
        private CancellationTokenSource m_Check;
        private ThirdPersonController m_Player;
        private StarterAssetsInputs m_Inputs;
        private bool m_PlayerWasEnabled;
        private CursorLockMode m_PrevLock;
        private bool m_PrevVisible;

        public static IUHBackendSettingsPanel ActiveInstance { get; private set; }
        public static bool IsAnyOpen => ActiveInstance != null && ActiveInstance.IsOpen;

        public bool IsOpen => m_Root != null && m_Root.activeSelf;
        public bool IsChecking => m_Check != null;
        public string Message => m_Message.text;
        public InputField Field => m_Field;

        public static IUHBackendSettingsPanel Create(Transform canvas, GuardianBackendService service)
        {
            // Clicks and taps need a raycaster on the canvas and an EventSystem in the scene.
            if (canvas.GetComponentInParent<Canvas>() is Canvas root && root.GetComponent<GraphicRaycaster>() == null)
                root.gameObject.AddComponent<GraphicRaycaster>();
            if (UnityEngine.EventSystems.EventSystem.current == null && FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
                new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            var host = new GameObject("BackendSettings", typeof(RectTransform));
            host.transform.SetParent(canvas, false);
            Stretch((RectTransform)host.transform, Vector2.zero, Vector2.one);
            var panel = host.AddComponent<IUHBackendSettingsPanel>();
            ActiveInstance = panel;
            panel.m_Service = service;
            panel.Build((RectTransform)host.transform);
            panel.m_Root.SetActive(false);
            return panel;
        }

        private void Build(RectTransform host)
        {
            var dim = NewImage("Dim", host, new Color(0f, 0f, 0f, 0.55f));
            Stretch(dim.rectTransform, Vector2.zero, Vector2.one);
            m_Root = dim.gameObject;

            var box = NewImage("Box", dim.rectTransform, new Color(0.06f, 0.08f, 0.14f, 0.96f));
            Stretch(box.rectTransform, new Vector2(0.3f, 0.32f), new Vector2(0.7f, 0.68f));

            var title = NewText("Title", box.rectTransform, "ĐỊA CHỈ MÁY CHỦ GUARDIAN", 30, TextAnchor.MiddleCenter);
            Stretch(title.rectTransform, new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.95f));
            var hint = NewText("Hint", box.rectTransform, "Nhập IP LAN của laptop chạy Docker, ví dụ 192.168.1.10 (cổng mặc định 5001).", 20, TextAnchor.MiddleCenter);
            hint.color = new Color(0.75f, 0.82f, 0.95f);
            Stretch(hint.rectTransform, new Vector2(0.05f, 0.66f), new Vector2(0.95f, 0.80f));

            var fieldBg = NewImage("Field", box.rectTransform, Color.white);
            Stretch(fieldBg.rectTransform, new Vector2(0.08f, 0.47f), new Vector2(0.92f, 0.63f));
            var fieldText = NewText("Text", fieldBg.rectTransform, "", 26, TextAnchor.MiddleLeft);
            fieldText.color = new Color(0.08f, 0.08f, 0.12f);
            fieldText.supportRichText = false;
            Stretch(fieldText.rectTransform, Vector2.zero, Vector2.one);
            fieldText.rectTransform.offsetMin = new Vector2(14f, 0f);
            fieldText.rectTransform.offsetMax = new Vector2(-14f, 0f);
            m_Field = fieldBg.gameObject.AddComponent<InputField>();
            m_Field.textComponent = fieldText;
            m_Field.targetGraphic = fieldBg;
            m_Field.lineType = InputField.LineType.SingleLine;
            m_Field.keyboardType = TouchScreenKeyboardType.URL;
            m_Field.onEndEdit.AddListener(_ => { if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) SaveAndCheck(); });

            m_Message = NewText("Message", box.rectTransform, "", 20, TextAnchor.MiddleCenter);
            Stretch(m_Message.rectTransform, new Vector2(0.05f, 0.27f), new Vector2(0.95f, 0.45f));

            NewButton("Save", box.rectTransform, "Lưu & kiểm tra", new Vector2(0.06f, 0.06f), new Vector2(0.40f, 0.22f), new Color(0.15f, 0.55f, 0.35f), SaveAndCheck);
            NewButton("Default", box.rectTransform, "Mặc định", new Vector2(0.43f, 0.06f), new Vector2(0.67f, 0.22f), new Color(0.3f, 0.32f, 0.4f), ResetToDefault);
            NewButton("Close", box.rectTransform, "Đóng [F7]", new Vector2(0.70f, 0.06f), new Vector2(0.94f, 0.22f), new Color(0.45f, 0.18f, 0.2f), Close);
        }

        private string CurrentUrl => m_Service != null && m_Service.Client != null ? m_Service.Client.BaseUrl : "";

        public void Toggle() { if (IsOpen) Close(); else Open(); }

        public void Open()
        {
            if (IsOpen) return;
            m_Root.SetActive(true);
            m_Field.text = CurrentUrl;
            m_Message.color = new Color(0.85f, 0.88f, 0.95f);
            m_Message.text = GuardianBackendConfig.HasCustomUrl ? "Đang dùng: " + CurrentUrl : "Đang dùng mặc định: " + CurrentUrl;
            FreePlayerInput(true);
            m_Field.Select();
            m_Field.ActivateInputField();
        }

        public void Close()
        {
            if (!IsOpen) return;
            CancelCheck();
            m_Root.SetActive(false);
            FreePlayerInput(false);
        }

        public void ResetToDefault()
        {
            GuardianBackendConfig.ResetBaseUrl();
            m_Field.text = CurrentUrl;
            CheckAndRetry(CurrentUrl);
        }

        public void SaveAndCheck()
        {
            if (!GuardianBackendConfig.TryNormalizeUrl(m_Field.text, out var url))
            {
                Show("Địa chỉ không hợp lệ. Ví dụ: 192.168.1.10 hoặc http://192.168.1.10:5001", false);
                return;
            }
            GuardianBackendConfig.SetBaseUrl(url);
            m_Field.text = url;
            CheckAndRetry(url);
        }

        private async void CheckAndRetry(string url)
        {
            CancelCheck();
            if (m_Service == null || m_Service.Client == null) { Show("Chưa có dịch vụ máy chủ trong scene.", false); return; }
            var check = m_Check = new CancellationTokenSource();
            Show("Đang kiểm tra " + url + " ...", null);
            try
            {
                var health = await m_Service.Client.GetHealthAsync(check.Token);
                if (check.IsCancellationRequested) return;
                m_Service.Outbox?.RetryFailed();
                int pending = m_Service.Outbox != null ? m_Service.Outbox.PendingCount : 0;
                switch (health.Status)
                {
                    case GuardianRequestStatus.Success:
                        Show($"Đã kết nối {url}. Đang gửi {pending} sự kiện chờ.", true);
                        break;
                    case GuardianRequestStatus.NetworkError when health.Error == "insecure_http_blocked":
                        Show("Bản build này chặn HTTP tới máy khác (Player Settings → Allow downloads over HTTP).", false);
                        break;
                    case GuardianRequestStatus.NetworkError:
                        Show($"Không kết nối được {url}. Kiểm tra cùng Wi-Fi và Docker đang chạy.", false);
                        break;
                    case GuardianRequestStatus.ServerError:
                        Show($"Máy chủ {url} đang lỗi (HTTP {health.HttpStatus}).", false);
                        break;
                    default:
                        Show($"{url} không phải máy chủ Guardian (HTTP {health.HttpStatus}).", false);
                        break;
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception error) { Show("Lỗi khi kiểm tra: " + error.GetType().Name, false); }
            finally { if (m_Check == check) { m_Check = null; } check.Dispose(); }
        }

        private void CancelCheck()
        {
            m_Check?.Cancel();
            m_Check = null;
        }

        private void Show(string text, bool? ok)
        {
            m_Message.text = text;
            m_Message.color = ok == null ? new Color(0.85f, 0.88f, 0.95f) : ok.Value ? new Color(0.45f, 1f, 0.6f) : new Color(1f, 0.5f, 0.45f);
        }

        private void Update()
        {
            if (Input.GetKeyDown(ToggleKey)) Toggle();
        }

        private void OnDestroy()
        {
            CancelCheck();
            if (ActiveInstance == this) ActiveInstance = null;
        }

        // While typing an address, the player must not walk, look around or fire.
        private void FreePlayerInput(bool open)
        {
            if (open)
            {
                var student = GameObject.Find("Campus Student") ?? GameObject.FindGameObjectWithTag("Player");
                m_Player = student != null ? student.GetComponent<ThirdPersonController>() : null;
                m_Inputs = student != null ? student.GetComponent<StarterAssetsInputs>() : null;
                m_PlayerWasEnabled = m_Player != null && m_Player.enabled;
                m_PrevLock = Cursor.lockState;
                m_PrevVisible = Cursor.visible;
                if (m_Player != null)
                {
                    m_Player.ResetMotion();
                    m_Player.enabled = false;
                }
                if (m_Inputs != null)
                {
                    m_Inputs.cursorLocked = false;
                    m_Inputs.cursorInputForLook = false;
                    m_Inputs.move = Vector2.zero;
                    m_Inputs.look = Vector2.zero;
                }
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }
            if (m_Player != null && m_PlayerWasEnabled) m_Player.enabled = true;
            if (m_Inputs != null)
            {
                m_Inputs.cursorLocked = m_PrevLock == CursorLockMode.Locked;
                m_Inputs.cursorInputForLook = true;
            }
            Cursor.lockState = m_PrevLock;
            Cursor.visible = m_PrevVisible;
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static Image NewImage(string name, RectTransform parent, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = color;
            return image;
        }

        private static Text NewText(string name, RectTransform parent, string text, int size, TextAnchor anchor)
        {
            var label = new GameObject(name, typeof(RectTransform)).AddComponent<Text>();
            label.transform.SetParent(parent, false);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.alignment = anchor;
            label.color = Color.white;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.raycastTarget = false;
            label.text = text;
            return label;
        }

        private static void NewButton(string name, RectTransform parent, string label, Vector2 min, Vector2 max, Color color, Action onClick)
        {
            var image = NewImage(name, parent, color);
            Stretch(image.rectTransform, min, max);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => onClick());
            var text = NewText("Label", image.rectTransform, label, 22, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform, Vector2.zero, Vector2.one);
        }
    }
}
