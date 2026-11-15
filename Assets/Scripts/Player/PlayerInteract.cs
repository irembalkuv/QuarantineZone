using UnityEngine;
using UnityEngine.InputSystem;

namespace QuarantineZone
{
    /// <summary>Anything the player can use with E (loot, notes, the market shutter).</summary>
    public interface IInteractable
    {
        string PromptText();
        void Interact(GameObject player);
    }

    /// <summary>Looks at objects in front of the camera; shows "E - ..." and uses them with E.</summary>
    public class PlayerInteract : MonoBehaviour
    {
        public Camera cam;
        public float range = 2.6f;

        GameHUD hud;
        IInteractable current;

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
                    current = hit.collider.GetComponentInParent<IInteractable>();
            }
            if (hud) hud.SetInteractPrompt(current != null ? current.PromptText() : null);

            var kb = Keyboard.current;
            if (current != null && kb != null && kb.eKey.wasPressedThisFrame)
                current.Interact(gameObject);
        }
    }
}
