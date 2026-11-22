using System.Collections;
using UnityEngine;

namespace QuarantineZone
{
    /// <summary>The heavy laboratory door (Level 3). Dead until the fuse box is powered, then E opens it.</summary>
    public class PowerDoor : MonoBehaviour, IInteractable
    {
        public Transform doorPanel;
        public GameObject exitTrigger;
        public float openHeight = 3.2f, openTime = 2.5f;
        public AudioClip deniedClip, openClip;

        bool powered, open, opening, toldPlayer;

        public void SetPowered() { powered = true; }

        public string PromptText()
        {
            if (open || opening) return null;
            return powered ? "Open the laboratory door" : "Try the door";
        }

        public void Interact(GameObject player)
        {
            if (open || opening) return;
            var hud = FindAnyObjectByType<GameHUD>();
            if (!powered)
            {
                if (deniedClip) AudioSource.PlayClipAtPoint(deniedClip, transform.position, 0.9f);
                if (hud)
                {
                    hud.ShowMessage("No power. The door won't move.");
                    if (!toldPlayer)
                    {
                        hud.SetObjective("Restore power to the laboratory door");
                        hud.ShowHint("The door is dead. The fuse box in the generator room was empty.");
                    }
                }
                toldPlayer = true;
                return;
            }
            StartCoroutine(Open());
        }

        IEnumerator Open()
        {
            opening = true;
            if (openClip) AudioSource.PlayClipAtPoint(openClip, transform.position, 1f);
            NoiseSystem.Emit(transform.position, 14f);
            Transform panel = doorPanel ? doorPanel : transform;
            Vector3 p0 = panel.position, p1 = p0 + Vector3.up * openHeight;
            for (float t = 0f; t <= openTime; t += Time.deltaTime)
            {
                panel.position = Vector3.Lerp(p0, p1, Mathf.SmoothStep(0f, 1f, t / openTime));
                yield return null;
            }
            panel.position = p1;
            foreach (var c in panel.GetComponentsInChildren<Collider>()) c.enabled = false;
            if (exitTrigger) exitTrigger.SetActive(true);
            open = true; opening = false;
        }
    }
}
