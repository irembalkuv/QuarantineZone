using UnityEngine;

namespace QuarantineZone
{
    /// <summary>
    /// Random sounds from the dark (growls, banging, distant roars) played at points around the level,
    /// sometimes with a short light flicker. Keeps the player on edge between fights.
    /// </summary>
    public class AmbientScares : MonoBehaviour
    {
        public AudioClip[] clips;
        public Transform[] points;
        public Light[] lightsToFlicker;
        public float minInterval = 16f, maxInterval = 34f;
        public float minDistance = 7f;
        [Range(0f, 1f)] public float volume = 0.6f;

        float timer;
        Transform player;

        void Start()
        {
            timer = Random.Range(minInterval * 0.5f, maxInterval * 0.5f);
            var pc = FindAnyObjectByType<PlayerController>();
            if (pc) player = pc.transform;
        }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f || clips == null || clips.Length == 0 || points == null || points.Length == 0) return;
            timer = Random.Range(minInterval, maxInterval);

            // pick a point that is not right next to the player
            Transform p = points[Random.Range(0, points.Length)];
            for (int i = 0; i < 4 && player && Vector3.Distance(p.position, player.position) < minDistance; i++)
                p = points[Random.Range(0, points.Length)];
            var clip = clips[Random.Range(0, clips.Length)];
            if (clip) AudioSource.PlayClipAtPoint(clip, p.position, volume);

            if (lightsToFlicker != null && lightsToFlicker.Length > 0 && Random.value < 0.5f)
            {
                var l = lightsToFlicker[Random.Range(0, lightsToFlicker.Length)];
                if (l && l.enabled) StartCoroutine(Flick(l));
            }
        }

        System.Collections.IEnumerator Flick(Light l)
        {
            for (int i = 0; i < 4; i++)
            {
                l.enabled = !l.enabled;
                yield return new WaitForSeconds(Random.Range(0.04f, 0.12f));
            }
        }
    }
}
