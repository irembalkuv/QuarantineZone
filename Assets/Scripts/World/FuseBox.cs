using System.Collections;
using UnityEngine;

namespace QuarantineZone
{
    /// <summary>
    /// Generator room fuse box (Level 3). Empty until the player brings the fuse; inserting it powers the
    /// laboratory door, swaps the emergency lights for the lab lights and the noise wakes up the wing.
    /// </summary>
    public class FuseBox : MonoBehaviour, IInteractable
    {
        public static bool CarryingFuse;

        public PowerDoor door;
        public Light[] surgeLights;          // flicker while the power comes back
        public Light[] lightsOnPower;        // switched on when powered
        public Light[] lightsOffPower;       // emergency lights, switched off when powered
        public Renderer[] indicators;        // red -> green
        public Material poweredMaterial;
        public EnemyAI[] enemiesToAlert;
        public AudioClip emptyClip, insertClip, powerClip, alarmClip;

        bool powered, toldPlayer;

        void Awake() { CarryingFuse = false; }

        public string PromptText()
        {
            if (powered) return null;
            return CarryingFuse ? "Insert the fuse" : "Check the fuse box";
        }

        public void Interact(GameObject player)
        {
            if (powered) return;
            var hud = FindAnyObjectByType<GameHUD>();
            if (!CarryingFuse)
            {
                if (emptyClip) AudioSource.PlayClipAtPoint(emptyClip, transform.position, 0.8f);
                if (hud)
                {
                    hud.ShowMessage("The fuse box is empty.");
                    if (!toldPlayer)
                    {
                        hud.SetObjective("Find a fuse for the generator room");
                        hud.ShowHint("The lab wing has no power. A spare fuse must be stored somewhere further down the old lab wing.");
                    }
                }
                toldPlayer = true;
                return;
            }
            StartCoroutine(PowerUp(player.transform, hud));
        }

        IEnumerator PowerUp(Transform player, GameHUD hud)
        {
            powered = true;
            CarryingFuse = false;
            if (insertClip) AudioSource.PlayClipAtPoint(insertClip, transform.position, 1f);
            if (hud) hud.ShowMessage("Fuse inserted...");
            yield return new WaitForSeconds(0.8f);

            // power surge: every light in the area stutters
            if (powerClip) AudioSource.PlayClipAtPoint(powerClip, transform.position, 1f);
            for (int i = 0; i < 10; i++)
            {
                foreach (var l in surgeLights) if (l) l.enabled = (i % 2 == 1);
                yield return new WaitForSeconds(Random.Range(0.05f, 0.18f));
            }
            foreach (var l in surgeLights) if (l) l.enabled = true;
            foreach (var l in lightsOffPower) if (l) l.enabled = false;
            foreach (var l in lightsOnPower) if (l) l.enabled = true;
            if (poweredMaterial) foreach (var r in indicators) if (r) r.sharedMaterial = poweredMaterial;
            if (door) door.SetPowered();

            // the noise wakes up the whole wing
            if (alarmClip) AudioSource.PlayClipAtPoint(alarmClip, player.position, 1f);
            NoiseSystem.Emit(transform.position, 45f);
            foreach (var e in enemiesToAlert) if (e) e.Alert(player.position);
            if (hud)
            {
                hud.SetObjective("Get to the laboratory door");
                hud.ShowHint("The lab door has power - and everything down there heard it. Run.");
            }
        }
    }
}
