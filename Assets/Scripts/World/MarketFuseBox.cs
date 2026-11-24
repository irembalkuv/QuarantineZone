using System.Collections;
using UnityEngine;

namespace QuarantineZone
{
    /// <summary>
    /// Level 2 storage room power panel. Turning it on powers the exit door,
    /// the noise wakes every infected in the store and they hunt the player.
    /// </summary>
    public class MarketFuseBox : MonoBehaviour, IInteractable
    {
        public GameObject exitTrigger;
        public PowerDoor door;
        public Light[] surgeLights;
        public Light[] lightsOnPower;
        public Light[] lightsOffPower;
        public AudioClip powerClip, alarmClip;
        public float realertInterval = 2f;

        bool powered;

        public string PromptText()
        {
            return powered ? null : "Turn on the power";
        }

        public void Interact(GameObject player)
        {
            if (powered) return;
            StartCoroutine(PowerUp(player.transform, FindAnyObjectByType<GameHUD>()));
        }

        IEnumerator PowerUp(Transform player, GameHUD hud)
        {
            powered = true;
            if (powerClip) AudioSource.PlayClipAtPoint(powerClip, transform.position, 1f);
            if (hud) hud.ShowMessage("Power restored...");

            for (int i = 0; i < 10; i++)
            {
                foreach (var l in surgeLights) if (l) l.enabled = (i % 2 == 1);
                yield return new WaitForSeconds(Random.Range(0.05f, 0.18f));
            }
            foreach (var l in surgeLights) if (l) l.enabled = true;
            foreach (var l in lightsOffPower) if (l) l.enabled = false;
            foreach (var l in lightsOnPower) if (l) l.enabled = true;
            if (door) door.SetPowered();
            if (exitTrigger) exitTrigger.SetActive(true);

            if (alarmClip) AudioSource.PlayClipAtPoint(alarmClip, player.position, 1f);
            NoiseSystem.Emit(transform.position, 60f);
            if (hud)
            {
                hud.SetObjective("RUN! Get to the exit door");
                hud.ShowHint("The whole store heard that. Don't stop.");
            }

            var enemies = FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
            while (player != null)
            {
                foreach (var e in enemies)
                    if (e && e.State != EnemyState.Chase && e.State != EnemyState.Attack)
                        e.Alert(player.position);
                yield return new WaitForSeconds(realertInterval);
            }
        }
    }
}