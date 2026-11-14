using UnityEngine;
using UnityEngine.UI;

namespace QuarantineZone
{
    /// <summary>Welcome scene: Start / Options / Exit (GDD). Also used by the Game Over scene (Retry / Main Menu).</summary>
    public class MainMenu : MonoBehaviour
    {
        public GameObject optionsPanel;
        public Slider volumeSlider;
        public Slider sensitivitySlider;
        public AudioSource uiSource;
        public AudioClip clickClip;

        void Start()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            PlayerController.LockCursor(false);
            GameState.ApplySettings();
            if (optionsPanel) optionsPanel.SetActive(false);
            if (volumeSlider) { volumeSlider.value = GameState.MasterVolume; volumeSlider.onValueChanged.AddListener(v => GameState.MasterVolume = v); }
            if (sensitivitySlider) { sensitivitySlider.value = GameState.MouseSensitivity; sensitivitySlider.onValueChanged.AddListener(v => GameState.MouseSensitivity = v); }
        }

        public void StartGame() { Click(); SceneFlow.Load(GameState.Level1Scene); }
        public void Retry() { Click(); SceneFlow.Load(GameState.LastLevel); }
        public void ToMainMenu() { Click(); SceneFlow.Load(GameState.MainMenuScene); }
        public void OpenOptions() { Click(); if (optionsPanel) optionsPanel.SetActive(true); }
        public void CloseOptions() { Click(); if (optionsPanel) optionsPanel.SetActive(false); PlayerPrefs.Save(); }

        public void ExitGame()
        {
            Click();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Click() { if (uiSource && clickClip) uiSource.PlayOneShot(clickClip); }
    }
}
