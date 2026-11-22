using UnityEngine;

namespace QuarantineZone
{
    /// <summary>The spare fuse for the generator room (Level 3). Picking it up can set off a scare.</summary>
    public class PowerFuse : MonoBehaviour, IInteractable
    {
        public AudioClip pickupClip;
        public ScareTrigger scareOnPickup;

        Vector3 basePos;

        void Start() { basePos = transform.position; }

        void Update()
        {
            transform.position = basePos + Vector3.up * (Mathf.Sin(Time.time * 2f) * 0.02f);
        }

        public string PromptText() { return "Pick up Fuse"; }

        public void Interact(GameObject player)
        {
            FuseBox.CarryingFuse = true;
            if (pickupClip) AudioSource.PlayClipAtPoint(pickupClip, transform.position, 1f);
            var hud = FindAnyObjectByType<GameHUD>();
            if (hud)
            {
                hud.ShowMessage("Picked up: Fuse");
                hud.SetObjective("Take the fuse back to the generator room");
            }
            if (scareOnPickup) scareOnPickup.Fire(player.transform);
            gameObject.SetActive(false);
        }
    }
}
