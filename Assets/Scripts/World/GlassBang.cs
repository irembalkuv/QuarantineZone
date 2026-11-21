using System.Collections;
using UnityEngine;

namespace QuarantineZone
{
    /// <summary>
    /// Jump scare in the laboratory: when the player walks past, a contained subject slams against its glass,
    /// with a bang and a light stutter. It stays behind the glass.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class GlassBang : MonoBehaviour
    {
        public Animator subject;
        public Transform glass;
        public AudioClip bangClip, growlClip;
        public Light[] lightsToFlicker;
        public int bangs = 3;
        bool fired;

        void OnTriggerEnter(Collider other)
        {
            if (fired || other.GetComponent<PlayerController>() == null) return;
            fired = true;
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            if (subject) { subject.speed = 1f; subject.SetTrigger("Attack"); }
            if (growlClip) AudioSource.PlayClipAtPoint(growlClip, glass ? glass.position : transform.position, 1f);
            for (int i = 0; i < bangs; i++)
            {
                if (bangClip) AudioSource.PlayClipAtPoint(bangClip, glass ? glass.position : transform.position, 1f);
                if (subject && i > 0) subject.SetTrigger("Attack");
                foreach (var l in lightsToFlicker) if (l) l.enabled = !l.enabled;
                Vector3 p = glass ? glass.localPosition : Vector3.zero;
                for (float t = 0f; t < 0.12f; t += Time.deltaTime)
                {
                    if (glass) glass.localPosition = p + Random.insideUnitSphere * 0.02f;
                    yield return null;
                }
                if (glass) glass.localPosition = p;
                yield return new WaitForSeconds(Random.Range(0.35f, 0.6f));
            }
            foreach (var l in lightsToFlicker) if (l) l.enabled = true;
        }
    }
}
