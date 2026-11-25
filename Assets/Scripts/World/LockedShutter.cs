using System.Collections;
using UnityEngine;

namespace QuarantineZone
{
    /// <summary>
    /// The rolling shutter of the MARKET 24 supermarket. It is locked until the player finds the shop key;
    /// with the key, E raises the shutter and enables the level exit behind it.
    /// </summary>
    public class LockedShutter : MonoBehaviour, IInteractable
    {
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
            return inv != null && inv.hasMarketKey ? "Unlock the shutter" : "Try the shutter";
        }

        public void Interact(GameObject player)
        {
            if (open || opening) return;
            var inv = player.GetComponent<PlayerInventory>();
            var hud = FindAnyObjectByType<GameHUD>();
            if (inv == null || !inv.hasMarketKey)
            {
                if (lockedClip) AudioSource.PlayClipAtPoint(lockedClip, transform.position, 0.9f);
                NoiseSystem.Emit(transform.position, 9f);   // rattling the shutter is loud
                if (hud)
                {
                    hud.ShowMessage("Locked. The shutter needs a key.");
                    if (!toldPlayer)
                    {
                        hud.SetObjective("Find the key to the supermarket shutter");
                        hud.ShowHint("The shop owner must have left a spare key somewhere. Search the second street and its back alley.");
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
            NoiseSystem.Emit(transform.position, 16f);      // the shutter is noisy - enemies nearby come to look
            if (hud) { hud.SetObjective("Get inside the supermarket"); hud.ShowMessage("The shutter is opening..."); }
            // roll the panel up into the housing: it gets shorter while its top edge stays in place
            Vector3 p0 = shutter.localPosition, s0 = shutter.localScale;
            float top = p0.y + s0.y * 0.5f;
            for (float t = 0f; t <= openTime; t += Time.deltaTime)
            {
                float k = Mathf.Lerp(1f, 0.04f, Mathf.SmoothStep(0f, 1f, t / openTime));
                shutter.localScale = new Vector3(s0.x, s0.y * k, s0.z);
                shutter.localPosition = new Vector3(p0.x, top - s0.y * k * 0.5f, p0.z);
                yield return null;
            }
            if (blocker) blocker.enabled = false;
            if (exitTrigger) exitTrigger.SetActive(true);
            open = true; opening = false;
        }
    }
}
