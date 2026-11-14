using UnityEngine;
using UnityEngine.InputSystem;

namespace QuarantineZone
{
    /// <summary>Esc pauses the game (GDD pause menu: Resume / Main Menu).</summary>
    public class PauseMenu : MonoBehaviour
    {
        public GameObject panel;
        public GameHUD hud;
        public AudioSource uiSource;
        public AudioClip clickClip;

        bool paused;

        void Start() { if (panel) panel.SetActive(false); }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
            if (hud != null && (hud.NoteOpen || hud.NoteClosedThisFrame)) return;
            if (InventoryUI.IsOpen) return;
            if (hud != null && hud.levelCompletePanel != null && hud.levelCompletePanel.activeSelf) return;
            if (paused) Resume(); else Pause();
        }

        public void Pause()
        {
            paused = true;
            if (panel) panel.SetActive(true);
            Time.timeScale = 0f;
            AudioListener.pause = true;
            PlayerController.LockCursor(false);
        }

        public void Resume()
        {
            WeaponController.BlockInput();
            Click();
            paused = false;
            if (panel) panel.SetActive(false);
            Time.timeScale = 1f;
            AudioListener.pause = false;
            PlayerController.LockCursor(true);
        }

        public void MainMenu()
        {
            Click();
            AudioListener.pause = false;
            SceneFlow.Load(GameState.MainMenuScene);
        }

        void Click() { if (uiSource && clickClip) uiSource.PlayOneShot(clickClip); }
    }
}
