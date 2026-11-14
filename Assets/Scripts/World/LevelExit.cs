using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuarantineZone
{
    /// <summary>End of Level 1: reaching the supermarket entrance completes the level.</summary>
    [RequireComponent(typeof(Collider))]
    public class LevelExit : MonoBehaviour
    {
        public AudioClip completeClip;
        bool done;

        void OnTriggerEnter(Collider other)
        {
            if (done || other.GetComponent<PlayerController>() == null) return;
            done = true;
            if (completeClip != null) AudioSource.PlayClipAtPoint(completeClip, other.transform.position, 1f);
            var hud = FindAnyObjectByType<GameHUD>();
            if (hud != null) hud.ShowLevelComplete();
        }
    }
}
