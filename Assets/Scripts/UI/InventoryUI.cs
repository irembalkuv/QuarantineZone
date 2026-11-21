using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace QuarantineZone
{
    /// <summary>
    /// Tab inventory screen (GDD inventory): pauses the game and shows item slots with icons and counts,
    /// an item description with a Use / Equip button, and the list of notes found (click to read again).
    /// The panel layout is created at runtime from the sprites and fonts assigned in the Inspector.
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        [Header("References")]
        public PlayerInventory inventory;
        public WeaponController weapons;
        public Flashlight flashlight;
        public GameHUD hud;

        [Header("Look")]
        public Font titleFont;
        public Font bodyFont;
        public Sprite panelSprite, slotSprite, slotSelectedSprite, buttonSprite, buttonHoverSprite;
        public Sprite iconKnife, iconPistol, iconBandage, iconBottle, iconCan, iconBattery, iconNote, iconKey;
        public Sprite iconShotgun;

        [Header("Audio")]
        public AudioSource uiSource;
        public AudioClip openClip, clickClip;

        public static bool IsOpen { get; private set; }

        enum Item { Knife, Pistol, Bandage, Bottle, Can, Battery, Key, Shotgun }

        class Slot { public Item item; public Image bg; public Image icon; public Text count; }

        GameObject root;
        readonly List<Slot> slots = new List<Slot>();
        Text detailName, detailDesc, notesHeader;
        Button useButton; Text useLabel;
        RectTransform notesList;
        readonly List<GameObject> noteButtons = new List<GameObject>();
        Item selected = Item.Knife;
        static readonly Color Off = new Color(0.9f, 0.88f, 0.83f);

        void Start()
        {
            Build();
            root.SetActive(false);
            IsOpen = false;
        }

        void OnDestroy() { IsOpen = false; }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (hud != null && (hud.NoteOpen || hud.NoteClosedThisFrame)) return;           // a note is shown on top
            if (hud != null && hud.levelCompletePanel != null && hud.levelCompletePanel.activeSelf) return;

            if (kb.tabKey.wasPressedThisFrame || kb.iKey.wasPressedThisFrame)
            {
                if (IsOpen) Close();
                else if (Time.timeScale > 0f) Open();               // not while paused / dead
            }
            else if (IsOpen && kb.escapeKey.wasPressedThisFrame) Close();

            if (IsOpen) Refresh();
        }

        // ------------------------------------------------------------------ open / close
        public void Open()
        {
            IsOpen = true;
            root.SetActive(true);
            Time.timeScale = 0f;
            PlayerController.LockCursor(false);
            if (uiSource && openClip) uiSource.PlayOneShot(openClip);
            RebuildNotes();
            Select(selected);
        }

        public void Close()
        {
            WeaponController.BlockInput();
            IsOpen = false;
            root.SetActive(false);
            Time.timeScale = 1f;
            PlayerController.LockCursor(true);
            Click();
        }

        // ------------------------------------------------------------------ data
        int Count(Item i)
        {
            switch (i)
            {
                case Item.Knife: return 1;
                case Item.Pistol: return weapons ? weapons.ammoInMag + weapons.reserveAmmo : 0;
                case Item.Bandage: return inventory ? inventory.bandages : 0;
                case Item.Bottle: return inventory ? inventory.bottles : 0;
                case Item.Can: return inventory ? inventory.cans : 0;
                case Item.Battery: return inventory ? inventory.batteries : 0;
                case Item.Key: return inventory && inventory.hasMarketKey ? 1 : 0;
                case Item.Shotgun: return weapons && weapons.hasShotgun ? 1 : 0;
            }
            return 0;
        }

        string CountLabel(Item i)
        {
            if (i == Item.Knife) return "";
            if (i == Item.Key) return "";
            if (i == Item.Pistol) return weapons ? weapons.ammoInMag + "/" + weapons.reserveAmmo : "";
            if (i == Item.Shotgun) return weapons && weapons.hasShotgun ? weapons.shellsInGun + "/" + weapons.reserveShells : "";
            return "x" + Count(i);
        }

        string Name(Item i)
        {
            switch (i)
            {
                case Item.Knife: return "COMBAT KNIFE";
                case Item.Pistol: return "PISTOL";
                case Item.Bandage: return "BANDAGE";
                case Item.Bottle: return "GLASS BOTTLE";
                case Item.Can: return "EMPTY CAN";
                case Item.Key: return Count(Item.Key) > 0 ? "SHOP KEY" : "EMPTY SLOT";
                case Item.Shotgun: return Count(Item.Shotgun) > 0 ? "PUMP SHOTGUN" : "EMPTY SLOT";
                default: return "BATTERY";
            }
        }

        string Desc(Item i)
        {
            switch (i)
            {
                case Item.Knife: return "Silent. Sneak up behind an enemy that hasn't noticed you and attack for a takedown.  [1]";
                case Item.Pistol: return "12-round magazine, 25 damage. Every shot is very loud and alerts enemies nearby.  [2]  R = reload";
                case Item.Bandage: return "Stops the bleeding. Restores " + (inventory ? inventory.bandageHeal : 25f) + " health.  [H]";
                case Item.Bottle: return "Throw it to make a loud crash. Enemies go to check the noise.  [G]";
                case Item.Can: return "A quieter distraction than a bottle. Thrown with [G].";
                case Item.Key: return Count(Item.Key) > 0 ? "Spare key to the MARKET 24 rolling shutter. Use it at the supermarket entrance." : "Nothing here yet.";
                case Item.Shotgun: return Count(Item.Shotgun) > 0 ? "6 shells, 8 pellets per shot. Devastating up close, weak at range. The loudest weapon you have.  [3]  R = reload shell by shell" : "Nothing here yet.";
                default: return "Fully recharges the flashlight.";
            }
        }

        string UseText(Item i)
        {
            switch (i)
            {
                case Item.Knife: case Item.Pistol: return weapons && weapons.Current == (i == Item.Knife ? WeaponType.Knife : WeaponType.Pistol) ? "EQUIPPED" : "EQUIP";
                case Item.Shotgun: return weapons && weapons.Current == WeaponType.Shotgun ? "EQUIPPED" : "EQUIP";
                case Item.Bandage: case Item.Battery: return "USE";
                default: return null;
            }
        }

        // ------------------------------------------------------------------ actions
        void Select(Item i)
        {
            selected = i;
            Click();
            Refresh();
        }

        void UseSelected()
        {
            Click();
            switch (selected)
            {
                case Item.Knife: if (weapons) weapons.Select(WeaponType.Knife); break;
                case Item.Pistol: if (weapons) weapons.Select(WeaponType.Pistol); break;
                case Item.Shotgun: if (weapons) weapons.Select(WeaponType.Shotgun); break;
                case Item.Bandage: if (inventory) inventory.UseBandage(); break;
                case Item.Battery: if (inventory) inventory.UseBattery(); break;
            }
            Refresh();
        }

        void ReadNote(int index)
        {
            if (inventory == null || hud == null || index >= inventory.notes.Count) return;
            Click();
            hud.ShowNote(inventory.notes[index].title, inventory.notes[index].text);
        }

        void Click() { if (uiSource && clickClip) uiSource.PlayOneShot(clickClip); }

        void Refresh()
        {
            foreach (var s in slots)
            {
                int c = Count(s.item);
                s.bg.sprite = s.item == selected ? slotSelectedSprite : slotSprite;
                s.count.text = CountLabel(s.item);
                var col = s.icon.color; col.a = c > 0 ? 1f : (s.item == Item.Key || s.item == Item.Shotgun ? 0f : 0.3f); s.icon.color = col;
            }
            detailName.text = Name(selected);
            detailDesc.text = Desc(selected);
            string u = UseText(selected);
            bool canUse = u != null && Count(selected) > 0 && u != "EQUIPPED";
            useButton.gameObject.SetActive(u != null);
            useButton.interactable = canUse;
            useLabel.text = u ?? "";
            if (noteButtons.Count != (inventory ? inventory.notes.Count : 0)) RebuildNotes();
        }

        void RebuildNotes()
        {
            foreach (var b in noteButtons) Destroy(b);
            noteButtons.Clear();
            int n = inventory ? inventory.notes.Count : 0;
            notesHeader.text = "NOTES  (" + n + ")";
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                var b = MakeButton(notesList, inventory.notes[i].title, new Vector2(0.5f, 1f), new Vector2(0, -i * 64f), new Vector2(430, 56), 24, iconNote);
                b.onClick.AddListener(() => ReadNote(idx));
                noteButtons.Add(b.gameObject);
            }
            if (n == 0)
            {
                var t = MakeText(notesList, "No notes found yet.", bodyFont, 24, new Color(0.7f, 0.7f, 0.65f), new Vector2(0.5f, 1f), new Vector2(0, -10), new Vector2(430, 40), TextAnchor.UpperCenter);
                noteButtons.Add(t.gameObject);
            }
        }

        // ------------------------------------------------------------------ layout (runtime)
        void Build()
        {
            root = new GameObject("Inventory Panel", typeof(RectTransform));
            var rt = (RectTransform)root.transform; rt.SetParent(transform, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var dim = root.AddComponent<Image>(); dim.color = new Color(0f, 0f, 0f, 0.72f);

            var c = new Vector2(0.5f, 0.5f);
            var panel = MakeImage(root.transform, panelSprite, c, Vector2.zero, new Vector2(1500, 820));
            panel.type = Image.Type.Sliced; panel.raycastTarget = true;
            var p = panel.transform;

            // the panel sprite already has the "INVENTORY" title printed on it
            MakeText(p, "Tab / Esc - close", bodyFont, 24, new Color(0.75f, 0.75f, 0.7f), new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(600, 36), TextAnchor.MiddleCenter);

            // GDD: 8 inventory slots (4 x 2). The key and shotgun slots fill when those items are found
            var items = new[] { Item.Knife, Item.Pistol, Item.Bandage, Item.Bottle, Item.Can, Item.Battery, Item.Key, Item.Shotgun };
            var icons = new[] { iconKnife, iconPistol, iconBandage, iconBottle, iconCan, iconBattery, iconKey, iconShotgun };
            for (int i = 0; i < items.Length; i++)
            {
                int col = i % 4, row = i / 4;
                var pos = new Vector2(-600 + col * 165, 175 - row * 165);
                var bg = MakeImage(p, slotSprite, c, pos, new Vector2(150, 150));
                bg.raycastTarget = true;
                var btn = bg.gameObject.AddComponent<Button>(); btn.targetGraphic = bg;
                var item = items[i];
                btn.onClick.AddListener(() => Select(item));
                var icon = MakeImage(bg.transform, icons[i], c, new Vector2(0, 8), new Vector2(96, 96));
                icon.preserveAspect = true;
                var cnt = MakeText(bg.transform, "", bodyFont, 24, Off, new Vector2(1f, 0f), new Vector2(-10, 6), new Vector2(130, 32), TextAnchor.LowerRight);
                cnt.rectTransform.pivot = new Vector2(1f, 0f);
                slots.Add(new Slot { item = item, bg = bg, icon = icon, count = cnt });
            }

            // detail box under the slots
            detailName = MakeText(p, "", titleFont, 36, new Color(0.88f, 0.7f, 0.08f), c, new Vector2(-370, -175), new Vector2(560, 50), TextAnchor.MiddleLeft);
            detailDesc = MakeText(p, "", bodyFont, 25, Off, c, new Vector2(-370, -245), new Vector2(560, 90), TextAnchor.UpperLeft);
            useButton = MakeButton(p, "USE", c, new Vector2(-470, -320), new Vector2(260, 64), 30, null);
            useLabel = useButton.GetComponentInChildren<Text>();
            useButton.onClick.AddListener(UseSelected);

            // notes on the right
            notesHeader = MakeText(p, "NOTES", titleFont, 36, new Color(0.88f, 0.7f, 0.08f), c, new Vector2(390, 220), new Vector2(460, 50), TextAnchor.MiddleCenter);
            var listGo = new GameObject("Notes List", typeof(RectTransform));
            notesList = (RectTransform)listGo.transform; notesList.SetParent(p, false);
            notesList.anchorMin = notesList.anchorMax = c; notesList.pivot = new Vector2(0.5f, 1f);
            notesList.anchoredPosition = new Vector2(390, 180); notesList.sizeDelta = new Vector2(460, 460);
        }

        Image MakeImage(Transform parent, Sprite s, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject("Image", typeof(RectTransform));
            var r = (RectTransform)go.transform; r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor; r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = pos; r.sizeDelta = size;
            var img = go.AddComponent<Image>(); img.sprite = s; img.raycastTarget = false;
            return img;
        }

        Text MakeText(Transform parent, string text, Font font, int size, Color color, Vector2 anchor, Vector2 pos, Vector2 box, TextAnchor align)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            var r = (RectTransform)go.transform; r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor; r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = box;
            var t = go.AddComponent<Text>(); t.text = text; t.font = font; t.fontSize = size; t.color = color; t.alignment = align; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        Button MakeButton(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, Sprite icon)
        {
            var img = MakeImage(parent, buttonSprite, anchor, pos, size);
            img.type = Image.Type.Sliced; img.raycastTarget = true;
            if (anchor.y == 1f) img.rectTransform.pivot = new Vector2(0.5f, 1f);
            var b = img.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.SpriteSwap;
            var ss = new SpriteState(); ss.highlightedSprite = buttonHoverSprite; ss.pressedSprite = buttonHoverSprite; ss.selectedSprite = buttonSprite; ss.disabledSprite = buttonSprite;
            b.spriteState = ss;
            float textX = 0f;
            if (icon != null)
            {
                var ic = MakeImage(img.transform, icon, new Vector2(0f, 0.5f), new Vector2(34, 0), new Vector2(40, 40)); ic.preserveAspect = true;
                textX = 22f;
            }
            MakeText(img.transform, label, bodyFont, fontSize, Off, new Vector2(0.5f, 0.5f), new Vector2(textX, 0), size - new Vector2(70, 0), TextAnchor.MiddleCenter);
            return b;
        }
    }
}
