using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuarantineZone
{
    /// <summary>
    /// End of a level: shows the "level cleared" panel for a moment, then loads the next level
    /// (GameState.NextLevel, or nextScene if it is set).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class LevelExit : MonoBehaviour
    {
        public AudioClip completeClip;
        public string nextScene;          // empty = the next level in GameState.NextLevel
        public float panelTime = 2.5f;
        public bool showPanel = true;     // false = go straight to the next level
        bool done;

        void OnTriggerEnter(Collider other)
        {
            if (done || other.GetComponent<PlayerController>() == null) return;
            done = true;
            if (completeClip != null) AudioSource.PlayClipAtPoint(completeClip, other.transform.position, 1f);
            var hud = FindAnyObjectByType<GameHUD>();
            if (showPanel && hud != null) hud.ShowLevelComplete();
            if (!showPanel) { var pc = other.GetComponent<PlayerController>(); if (pc) pc.InputLocked = true; panelTime = 0.3f; }
            string next = string.IsNullOrEmpty(nextScene) ? GameState.NextLevel(SceneManager.GetActiveScene().name) : nextScene;
            if (!string.IsNullOrEmpty(next)) StartCoroutine(LoadNext(next));
        }

        IEnumerator LoadNext(string next)
        {
            yield return new WaitForSecondsRealtime(panelTime);
            SceneFlow.Load(next);
        }
    }
}
