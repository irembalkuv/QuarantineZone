using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace QuarantineZone
{
    /// <summary>
    /// HUD from the GDD: health bar, ammo counter, flashlight battery, objective text,
    /// noise indicator, interaction prompt, enemy awareness eye, messages, notes and the level-complete panel.
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        [Header("Player")]
        public PlayerHealth health;
        public PlayerController controller;
        public WeaponController weapons;
        public Flashlight flashlight;
        public PlayerInventory inventory;

        [Header("Bars")]
        public Image healthFill;
        public Image batteryFill;

        [Header("Texts")]
        public Text ammoText;
        public Text objectiveText;
        public Text messageText;
        public Text hintText;
        public Text promptText;
        public Text itemsText;
        public GameObject promptRoot;

        [Header("Icons")]
        public Image noiseIcon;
        public Sprite[] noiseSprites;   // silent, low, medium, high
        public Image eyeIcon;
        public Sprite eyeHidden, eyeSuspicious, eyeDetected;
        public Image crosshair;
        public Sprite crosshairNormal, crosshairInteract;

        [Header("Panels")]
        public GameObject notePanel;
        public Text noteTitle;
        public Text noteBody;
        public GameObject levelCompletePanel;

        [Header("Audio")]
        public AudioSource uiSource;
        public AudioClip noteOpenClip;

        float messageTimer, hintTimer;
        bool noteOpen;

        void Start()
        {
            if (notePanel) notePanel.SetActive(false);
            if (levelCompletePanel) levelCompletePanel.SetActive(false);
            if (messageText) messageText.text = "";
            if (hintText) hintText.text = "";
            SetInteractPrompt(null);
        }

        void Update()
        {
            if (health && healthFill) healthFill.fillAmount = health.Health / health.maxHealth;
            if (flashlight && batteryFill) batteryFill.fillAmount = flashlight.Battery / flashlight.maxBattery;

            if (weapons && ammoText)
            {
                if (weapons.Current == WeaponType.Knife) ammoText.text = "KNIFE";
                else if (weapons.Current == WeaponType.Shotgun) ammoText.text = weapons.IsReloading ? "RELOADING..." : weapons.shellsInGun + " / " + weapons.reserveShells;
                else ammoText.text = weapons.IsReloading ? "RELOADING..." : weapons.ammoInMag + " / " + weapons.reserveAmmo;
            }
            if (inventory && itemsText)
                itemsText.text = "Bandage x" + inventory.bandages + "   Throwables x" + inventory.Throwables + "   [Tab] Inventory";

            if (controller && noiseIcon && noiseSprites != null && noiseSprites.Length >= 4)
            {
                int i = 0;
                switch (controller.State)
                {
                    case MoveState.Crouch: i = 0; break;
                    case MoveState.Walk: i = 1; break;
                    case MoveState.Run: i = 2; break;
                    default: i = 0; break;
                }
                if (weapons && Time.time < weaponsLastShot + 0.6f) i = 3;
                noiseIcon.sprite = noiseSprites[i];
            }
            UpdateEye();

            if (messageTimer > 0f) { messageTimer -= Time.unscaledDeltaTime; if (messageTimer <= 0f && messageText) messageText.text = ""; }
            if (hintTimer > 0f) { hintTimer -= Time.unscaledDeltaTime; if (hintTimer <= 0f && hintText) hintText.text = ""; }

            var kb = Keyboard.current;
            if (noteOpen && kb != null && (kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                CloseNote();

            var mouse = Mouse.current;
            if (weapons && mouse != null && mouse.leftButton.wasPressedThisFrame && ((weapons.Current == WeaponType.Pistol && weapons.ammoInMag > 0) || (weapons.Current == WeaponType.Shotgun && weapons.shellsInGun > 0)))
                weaponsLastShot = Time.time;
        }

        float weaponsLastShot = -10f;

        void UpdateEye()
        {
            if (eyeIcon == null) return;
            bool chase = false, suspicious = false;
            foreach (var e in FindObjectsByType<EnemyAI>())
            {
                if (e.State == EnemyState.Chase || e.State == EnemyState.Attack) chase = true;
                else if (e.State == EnemyState.Investigate || e.State == EnemyState.Search) suspicious = true;
            }
            eyeIcon.sprite = chase ? eyeDetected : (suspicious ? eyeSuspicious : eyeHidden);
        }

        public void SetInteractPrompt(string text)
        {
            bool show = !string.IsNullOrEmpty(text) && !noteOpen;
            if (promptRoot) promptRoot.SetActive(show);
            if (promptText && show) promptText.text = text;
            if (crosshair) crosshair.sprite = show && crosshairInteract ? crosshairInteract : crosshairNormal;
        }

        public void SetObjective(string text) { if (objectiveText) objectiveText.text = text; }

        public void ShowMessage(string text, float seconds = 2.5f)
        {
            if (messageText == null) return;
            messageText.text = text; messageTimer = seconds;
        }

        public void ShowHint(string text, float seconds = 7f)
        {
            if (hintText == null) return;
            hintText.text = text; hintTimer = seconds;
        }

        public void ShowNote(string title, string body)
        {
            if (notePanel == null) return;
            noteOpen = true;
            notePanel.SetActive(true);
            if (noteTitle) noteTitle.text = title;
            if (noteBody) noteBody.text = body;
            if (uiSource && noteOpenClip) uiSource.PlayOneShot(noteOpenClip);
            Time.timeScale = 0f;
        }

        public void CloseNote()
        {
            WeaponController.BlockInput();
            noteOpen = false;
            noteClosedFrame = Time.frameCount;
            if (notePanel) notePanel.SetActive(false);
            Time.timeScale = InventoryUI.IsOpen ? 0f : 1f;   // reading from the inventory keeps it paused
        }

        public bool NoteOpen { get { return noteOpen; } }
        int noteClosedFrame = -1;
        public bool NoteClosedThisFrame { get { return noteClosedFrame == Time.frameCount; } }

        public void ShowLevelComplete()
        {
            if (levelCompletePanel) levelCompletePanel.SetActive(true);
            if (controller) controller.InputLocked = true;
            PlayerController.LockCursor(false);
            Time.timeScale = 0f;
        }

        // ---- buttons ----
        public void GoToMainMenu() { SceneFlow.Load(GameState.MainMenuScene); }
        public void RestartLevel() { SceneFlow.Load(GameState.Level1Scene); }
    }
}
