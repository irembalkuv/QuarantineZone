using UnityEngine;

namespace QuarantineZone
{
    /// <summary>Loads another scene when the player walks in (e.g. the lab's service elevator -> Ending).</summary>
    [RequireComponent(typeof(Collider))]
    public class SceneLoadTrigger : MonoBehaviour
    {
        public string sceneName = "Ending";
        public float delay = 0.5f;
        bool done;

        void OnTriggerEnter(Collider other)
        {
            if (done || other.GetComponent<PlayerController>() == null) return;
            done = true;
            var pc = other.GetComponent<PlayerController>();
            if (pc) pc.InputLocked = true;
            Invoke(nameof(Load), delay);
        }

        void Load() { SceneFlow.Load(sceneName); }
    }
}
