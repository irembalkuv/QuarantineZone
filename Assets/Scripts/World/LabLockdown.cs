using System.Collections;
using UnityEngine;

namespace QuarantineZone
{
    /// <summary>
    /// Laboratory finale: when the player makes the final choice the facility goes into lockdown.
    /// White lights die, red alarm lights come on, reinforcements arrive and the service elevator opens.
    /// </summary>
    public class LabLockdown : MonoBehaviour
    {
        public Light[] normalLights, alarmLights;
        public GameObject[] reinforcements;
        public EnemyAI[] alertOnLockdown;
        public Transform elevatorDoor;
        public GameObject elevatorExit;
        public GameObject vossAtDesk, vossAtElevator;
        public GameObject[] containmentGlass;     // removed in the breach
        public EnemyAI[] containedSubjects;       // disabled until the breach
        public AudioClip breachClip;
        public AudioClip alarmClip, radioClip, doorClip;

        public bool Done { get; private set; }

        public void Begin(int choice, Transform player)
        {
            if (Done) return;
            Done = true;
            EndingState.Choice = choice;
            StartCoroutine(Run(choice, player));
        }

        IEnumerator Run(int choice, Transform player)
        {
            var hud = FindAnyObjectByType<GameHUD>();
            if (vossAtDesk) vossAtDesk.SetActive(false);
            if (alarmClip) AudioSource.PlayClipAtPoint(alarmClip, player.position, 1f);
            for (int i = 0; i < 8; i++)
            {
                foreach (var l in normalLights) if (l) l.enabled = (i % 2 == 0);
                yield return new WaitForSeconds(Random.Range(0.06f, 0.16f));
            }
            foreach (var l in normalLights) if (l) l.enabled = false;
            foreach (var l in alarmLights) if (l) { l.enabled = true; if (!l.GetComponent<LightFlicker>()) l.gameObject.AddComponent<LightFlicker>(); }
            if (hud)
            {
                hud.SetObjective("Get to the service elevator!");
                hud.ShowHint(choice == 1
                    ? "Voss ran ahead to the service elevator. Security is sealing the lab - move!"
                    : "The upload is running and Voss is heading for the service elevator. Security knows what you did - go!");
            }
            yield return new WaitForSeconds(1.2f);

            // containment breach: the glass gives way and the test subjects get out
            foreach (var g in containmentGlass)
                if (g) { if (breachClip) AudioSource.PlayClipAtPoint(breachClip, g.transform.position, 1f); g.SetActive(false); }
            foreach (var e in containedSubjects) if (e) { var a = e.GetComponentInChildren<Animator>(); if (a) a.speed = 1f; e.enabled = true; }
            if (hud && containmentGlass != null && containmentGlass.Length > 0) hud.ShowMessage("WARNING: CONTAINMENT BREACH", 4f);
            yield return new WaitForSeconds(0.3f);
            foreach (var e in containedSubjects) if (e && e.State != EnemyState.Dead) e.Alert(player.position);

            yield return new WaitForSeconds(0.6f);
            if (radioClip) AudioSource.PlayClipAtPoint(radioClip, player.position, 1f);
            foreach (var g in reinforcements) if (g) g.SetActive(true);
            foreach (var e in alertOnLockdown) if (e && e.State != EnemyState.Dead) e.Alert(player.position);
            if (vossAtElevator) vossAtElevator.SetActive(true);

            // open the elevator
            if (doorClip && elevatorDoor) AudioSource.PlayClipAtPoint(doorClip, elevatorDoor.position, 1f);
            if (elevatorDoor)
            {
                Vector3 p0 = elevatorDoor.position, p1 = p0 + Vector3.up * 3.2f;
                for (float t = 0f; t < 2f; t += Time.deltaTime) { elevatorDoor.position = Vector3.Lerp(p0, p1, t / 2f); yield return null; }
                foreach (var c in elevatorDoor.GetComponentsInChildren<Collider>()) c.enabled = false;
            }
            if (elevatorExit) elevatorExit.SetActive(true);
        }
    }
}
