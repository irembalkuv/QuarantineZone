using System.Collections;
using UnityEngine;

namespace QuarantineZone
{
    /// <summary>
    /// The rolling shutter of the MARKET 24 supermarket. It is locked until the player finds the shop key;
    /// with the key, E raises the shutter and enables the level exit behind it.
    /// </summary>
    public class LockedDoor : MonoBehaviour, IInteractable
    {
        public Transform hinge;
        public float openAngle = 90f;
        public Transform shutter;          // the moving panel
        public Collider blocker;           // stops the player while closed
        public GameObject exitTrigger;     // LevelExit behind the shutter (disabled until open)
        public float openTime = 2.2f;
        public AudioClip lockedClip, openClip;

        bool open, opening, toldPlayer;

        public string PromptText()
        {
            if (open || opening) return null;
            var inv = FindAnyObjectByType<PlayerInventory>();
            return inv != null && inv.hasStorageKey ? "Unlock the shutter" : "Try the shutter";
        }

        public void Interact(GameObject player)
        {
            if (open || opening) return;
            var inv = player.GetComponent<PlayerInventory>();
            var hud = FindAnyObjectByType<GameHUD>();
            if (inv == null || !inv.hasStorageKey)
            {
                if (lockedClip) AudioSource.PlayClipAtPoint(lockedClip, transform.position, 0.9f);
                NoiseSystem.Emit(transform.position, 90f);   // rattling the shutter is loud
                if (hud)
                {
                    hud.ShowMessage("Locked. The shutter needs a key.");
                    if (!toldPlayer)
                    {
                        hud.SetObjective("Find the key to the supermarket shutter");
                        hud.ShowHint("The shop owner must have left a spare key somewhere.");
                    }
                }
                toldPlayer = true;
                return;
            }
            StartCoroutine(Open(hud));
        }

        IEnumerator Open(GameHUD hud)
        {
            opening = true;
            if (openClip) AudioSource.PlayClipAtPoint(openClip, transform.position, 1f);
            if (hud) hud.ShowMessage("The door is open.");

            Quaternion start = hinge.localRotation;
            Quaternion end = start * Quaternion.Euler(0f, openAngle, 0f);

            for (float t = 0f; t <= openTime; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / openTime);
                hinge.localRotation = Quaternion.Slerp(start, end, k);
                yield return null;
            }

            hinge.localRotation = end;
            open = true; opening = false;
        }
    }
}
