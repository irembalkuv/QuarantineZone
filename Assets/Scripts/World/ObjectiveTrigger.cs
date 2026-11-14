using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuarantineZone
{
    /// <summary>Tutorial / objective trigger: when the player walks in, the objective text changes.</summary>
    [RequireComponent(typeof(Collider))]
    public class ObjectiveTrigger : MonoBehaviour
    {
        [TextArea] public string objective;
        [TextArea] public string hint;
        public bool once = true;
        bool done;

        void OnTriggerEnter(Collider other)
        {
            if (done || other.GetComponent<PlayerController>() == null) return;
            done = once;
            var hud = FindAnyObjectByType<GameHUD>();
            if (hud == null) return;
            if (!string.IsNullOrEmpty(objective)) hud.SetObjective(objective);
            if (!string.IsNullOrEmpty(hint)) hud.ShowHint(hint);
        }
    }
}
