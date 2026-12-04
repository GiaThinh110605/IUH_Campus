using IUHCampus.Guardian.Basketball;
using IUHCampus.Guardian.Match3;
using IUHCampus.Guardian.SkyRaid;
using IUHCampus.Guardian.Story;
using StarterAssets;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace IUHCampus.Guardian.Wardrobe
{
    /// <summary>
    /// [R] after the story: the camera turns to face the player, A/D try the outfits on, [E] buys (gold) or wears,
    /// dragging the mouse turns the player, [Esc] leaves and puts the outfit actually worn back on.
    /// </summary>
    public sealed class IUHWardrobe : MonoBehaviour
    {
        public const string OwnedKey = "IUH_WARDROBE_OWNED", WornKey = "IUH_WARDROBE_WORN";
        public const string LockedMessage = "Hoàn thành cốt truyện để mở Tủ đồ";
        const string BusyMessage = "Không mở Tủ đồ được lúc này";
        const float DragDegreesPerPixel = .35f;
        const float PreviewDistance = 4.4f;   // closer than walking (6 m), whole body still in view

        [SerializeField] IUHWardrobeCatalog m_Catalog;

        static int s_OpenCount, s_LastCloseFrame = -1;

        /// <summary>Open, or closed on this very frame (the [Esc] that closed it must not also free the cursor).</summary>
        public static bool BlocksExplorationInput => s_OpenCount > 0 || s_LastCloseFrame == Time.frameCount;

        /// <summary>Tests force the story state; null uses the story director.</summary>
        public static bool? StoryCompleteOverride { get; set; }

        public bool IsOpen { get; private set; }
        public int Index { get; private set; }
        public string Message { get; private set; } = "";
        public WardrobeState State { get; private set; }

        Transform m_Player;
        ThirdPersonController m_Controller;
        bool m_ControllerWasEnabled;
        Quaternion m_SavedRotation;
        Vector3 m_SavedCameraForward;
        int m_ShownIndex, m_ReapplyFrame = -1;
        IUHWardrobeHUD m_HUD;

        public void Configure(IUHWardrobeCatalog catalog, Transform player)
        {
            m_Catalog = catalog;
            m_Player = player;
        }

        void Awake()
        {
            m_HUD = IUHWardrobeHUD.Create();
            m_HUD.OnPrevClicked += Prev;
            m_HUD.OnNextClicked += Next;
            m_HUD.OnConfirmClicked += Confirm;
            m_HUD.OnCloseClicked += Close;
        }

        void Start()
        {
            if (m_Catalog == null || m_Catalog.outfits.Length == 0) { enabled = false; return; }
            State = new WardrobeState(m_Catalog.ToEntries());
            State.Load(PlayerPrefs.GetString(OwnedKey, ""), PlayerPrefs.GetString(WornKey, ""));
            m_ShownIndex = 0;   // the scene player wears the default model
            if (FindPlayer() != null) Show(State.IndexOf(State.Worn));
        }

        void OnDestroy()
        {
            if (IsOpen) Close();
            if (m_HUD != null) Destroy(m_HUD.gameObject);
        }

        static bool StoryComplete =>
            StoryCompleteOverride ?? (IUHStoryDirector.Instance != null && IUHStoryDirector.Instance.IsFreeRoam);

        static bool OtherActivityRunning()
        {
            if (IUHSkyRaidDirector.AnyRunning || IUHBasketballCourt.BlocksExplorationInput) return true;
            var match3 = Match3CombatManager.Instance;
            if (match3 != null && match3.BlocksExplorationInput) return true;
            var shop = IUHUpgradeShopUI.Instance;
            if (shop != null && shop.IsOpen) return true;
            var story = IUHStoryDirector.Instance;
            if (story != null && story.IsDialogueBusy) return true;
            return World.IUHConceptPreviewController.IsAnyUIOpen();
        }

        // Opening disables the controller, which would leave the player hanging mid-jump or mid-flight.
        bool InTheAir()
        {
            var controller = m_Player.GetComponent<ThirdPersonController>();
            if (controller != null && !controller.Grounded) return true;
            var flight = m_Player.GetComponent<Combat.IUHAerialFlightController>();
            return flight != null && flight.IsFlying;
        }

        public bool TryOpen()
        {
            if (IsOpen || State == null || FindPlayer() == null) return false;
            if (!StoryComplete) { Say(LockedMessage); return false; }
            if (OtherActivityRunning() || InTheAir()) { Say(BusyMessage); return false; }

            IsOpen = true;
            s_OpenCount++;
            m_SavedRotation = m_Player.rotation;
            m_Controller = m_Player.GetComponent<ThirdPersonController>();
            if (m_Controller != null)
            {
                m_ControllerWasEnabled = m_Controller.enabled;
                var target = m_Controller.CinemachineCameraTarget;
                m_SavedCameraForward = target != null ? target.transform.forward : m_Player.forward;
                if (m_Controller.isActiveAndEnabled) m_Controller.ResetMotion();
                m_Controller.enabled = false;
                // Look back at the player's face, slightly down.
                m_Controller.SetCameraOrientation(-m_Player.forward + Vector3.down * .12f);
            }
            Core.IUHCameraZoom.TemporaryDistance = PreviewDistance;
            Index = State.IndexOf(State.Worn);
            m_HUD.ShowWardrobe(true);
            Refresh();
            return true;
        }

        public void Next() => Step(1);
        public void Prev() => Step(-1);

        void Step(int delta)
        {
            if (!IsOpen) return;
            int count = State.Entries.Count;
            Index = ((Index + delta) % count + count) % count;
            Show(Index);
            Refresh();
        }

        /// <summary>[E]: buy the outfit shown (and wear it), or wear it when already owned.</summary>
        public void Confirm()
        {
            if (!IsOpen) return;
            var entry = State.Entries[Index];
            var inventory = IUHGuardianInventory.Instance;
            int gold = inventory != null ? inventory.Gold : 0;
            switch (State.ButtonFor(entry.Id, gold))
            {
                case OutfitButton.Buy:
                    if (inventory != null && inventory.TrySpendGold(entry.Price) && State.TryBuy(entry.Id, gold, out _))
                    {
                        Save();
                        m_HUD.Flash("Đã mua " + entry.Name + "!");
                    }
                    break;
                case OutfitButton.Wear:
                    State.Wear(entry.Id);
                    Save();
                    m_HUD.Flash("Đã mặc " + entry.Name);
                    break;
            }
            Refresh();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            s_OpenCount = Mathf.Max(0, s_OpenCount - 1);
            s_LastCloseFrame = Time.frameCount;
            m_ReapplyFrame = Time.frameCount + 1;
            Show(State.IndexOf(State.Worn));
            Core.IUHCameraZoom.TemporaryDistance = null;
            if (m_Player != null) m_Player.rotation = m_SavedRotation;
            if (m_Controller != null)
            {
                m_Controller.SetCameraOrientation(m_SavedCameraForward);
                m_Controller.enabled = m_ControllerWasEnabled;
            }
            m_HUD.ShowWardrobe(false);
        }

        void Show(int index)
        {
            if (index < 0 || index == m_ShownIndex || m_Player == null) return;
            var prefab = m_Catalog.outfits[index].prefab;
            if (prefab == null) return;
            IUHOutfitSwapper.Apply(m_Player.gameObject, prefab);
            m_ShownIndex = index;
        }

        void Save()
        {
            PlayerPrefs.SetString(OwnedKey, State.SerializeOwned());
            PlayerPrefs.SetString(WornKey, State.Worn);
            PlayerPrefs.Save();
        }

        void Say(string text)
        {
            Message = text;
            m_HUD.Flash(text);
        }

        void Refresh()
        {
            if (!IsOpen) return;
            var entry = State.Entries[Index];
            var inventory = IUHGuardianInventory.Instance;
            int gold = inventory != null ? inventory.Gold : 0;
            m_HUD.SetOutfit(entry.Name, Index, State.Entries.Count, entry.Price, gold, State.ButtonFor(entry.Id, gold));
        }

        void Update()
        {
            if (m_ReapplyFrame >= 0 && Time.frameCount >= m_ReapplyFrame)
            {
                // Re-lock the cursor / camera the way the exploration controller normally does.
                m_ReapplyFrame = -1;
                var preview = m_Player != null ? m_Player.GetComponent<World.IUHConceptPreviewController>() : null;
                if (preview != null) preview.Apply();
            }
            if (State == null) return;

            if (!IsOpen)
            {
                if (Pressed(KeyCode.R) && !TypingInUI()) TryOpen();
                return;
            }
            if (IUHSkyRaidDirector.AnyRunning || Pressed(KeyCode.Escape)) { Close(); return; }
            if (Pressed(KeyCode.A) || Pressed(KeyCode.LeftArrow)) Prev();
            else if (Pressed(KeyCode.D) || Pressed(KeyCode.RightArrow)) Next();
            if (Pressed(KeyCode.E) || Pressed(KeyCode.Return)) Confirm();
            float drag = MouseDragX();
            if (drag != 0f && m_Player != null) m_Player.Rotate(0f, -drag * DragDegreesPerPixel, 0f, Space.World);
            Refresh();
        }

        Transform FindPlayer()
        {
            if (m_Player == null)
            {
                var student = GameObject.Find("Campus Student");
                if (student != null) m_Player = student.transform;
            }
            return m_Player;
        }

        static bool TypingInUI()
        {
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            return selected != null && selected.GetComponent<InputField>() != null;
        }

        static bool Pressed(KeyCode key)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                Key k = key switch
                {
                    KeyCode.R => Key.R, KeyCode.E => Key.E, KeyCode.A => Key.A, KeyCode.D => Key.D,
                    KeyCode.Escape => Key.Escape, KeyCode.Return => Key.Enter,
                    KeyCode.LeftArrow => Key.LeftArrow, KeyCode.RightArrow => Key.RightArrow, _ => Key.None,
                };
                if (k != Key.None && kb[k].wasPressedThisFrame) return true;
            }
#endif
            try { return Input.GetKeyDown(key); } catch { return false; }
        }

        static float MouseDragX()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null) return Mouse.current.leftButton.isPressed ? Mouse.current.delta.ReadValue().x : 0f;
#endif
            try { return Input.GetMouseButton(0) ? Input.GetAxis("Mouse X") * 10f : 0f; } catch { return 0f; }
        }
    }
}
