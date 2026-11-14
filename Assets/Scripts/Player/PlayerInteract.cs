using UnityEngine;
using UnityEngine.InputSystem;

namespace QuarantineZone
{
    /// <summary>Looks at objects in front of the camera; shows "E - Pick up ..." and picks items up with E.</summary>
    public class PlayerInteract : MonoBehaviour
    {
        public Camera cam;
        public float range = 2.6f;

        GameHUD hud;
        Pickup current;

        void Start()
        {
            hud = FindAnyObjectByType<GameHUD>();
        }

        void Update()
        {
            current = null;
            if (Time.timeScale > 0f)
            {
                RaycastHit hit;
                if (Physics.SphereCast(cam.transform.position, 0.15f, cam.transform.forward, out hit, range, ~0, QueryTriggerInteraction.Collide))
                    current = hit.collider.GetComponentInParent<Pickup>();
            }
            if (hud) hud.SetInteractPrompt(current != null ? current.PromptText() : null);

            var kb = Keyboard.current;
            if (current != null && kb != null && kb.eKey.wasPressedThisFrame)
                current.Collect(gameObject);
        }
    }
}
