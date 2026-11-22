using System.Collections;
using UnityEngine;

namespace QuarantineZone
{
    /// <summary>
    /// Scripted horror moment: when the player walks in, the lights flicker and die, a scream comes
    /// from the dark and the listed enemies rush toward the player.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ScareTrigger : MonoBehaviour
    {
        public Light[] lightsToKill;
        public AudioClip screamClip;
        public Transform screamPoint;
        public EnemyAI[] enemiesToAlert;
        public float enemyDelay = 1.2f;
        bool fired;

        void OnTriggerEnter(Collider other)
        {
            if (fired || other.GetComponent<PlayerController>() == null) return;
            fired = true;
            StartCoroutine(Run(other.transform));
        }

        /// <summary>Starts the scare from code (for example when an item is picked up).</summary>
        public void Fire(Transform player)
        {
            if (fired) return;
            fired = true;
            StartCoroutine(Run(player));
        }

        IEnumerator Run(Transform player)
        {
            // flicker, then darkness
            for (int i = 0; i < 6; i++)
            {
                foreach (var l in lightsToKill) if (l) l.enabled = (i % 2 == 1);
                yield return new WaitForSeconds(Random.Range(0.05f, 0.15f));
            }
            foreach (var l in lightsToKill)
                if (l) { var f = l.GetComponent<LightFlicker>(); if (f) f.enabled = false; l.enabled = false; }
            if (screamClip) AudioSource.PlayClipAtPoint(screamClip, screamPoint ? screamPoint.position : transform.position, 1f);
            yield return new WaitForSeconds(enemyDelay);
            foreach (var e in enemiesToAlert) if (e) e.Alert(player.position);
        }
    }
}
