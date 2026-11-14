using System.Collections.Generic;
using UnityEngine;

namespace QuarantineZone
{
    /// <summary>
    /// Calm music while hidden, tense music while any enemy is chasing (GDD sound design).
    /// Plays a horror stinger the moment the player is first detected.
    /// </summary>
    public class MusicManager : MonoBehaviour
    {
        public AudioSource calmSource;
        public AudioSource tenseSource;
        public AudioSource stingerSource;
        public AudioClip stingerClip;
        public float musicVolume = 0.45f;
        public float fadeSpeed = 0.6f;

        static MusicManager instance;
        static readonly HashSet<EnemyAI> chasers = new HashSet<EnemyAI>();
        float stingerCooldown;

        void Awake()
        {
            instance = this;
            chasers.Clear();
            GameState.ApplySettings();
        }

        void OnDestroy() { if (instance == this) instance = null; }

        public static void ReportChase(EnemyAI enemy, bool chasing)
        {
            if (chasing)
            {
                bool first = chasers.Count == 0;
                chasers.Add(enemy);
                if (first && instance != null) instance.PlayStinger();
            }
            else chasers.Remove(enemy);
        }

        void PlayStinger()
        {
            if (stingerCooldown > 0f || stingerSource == null || stingerClip == null) return;
            stingerSource.PlayOneShot(stingerClip, 0.8f);
            stingerCooldown = 12f;
        }

        void Update()
        {
            stingerCooldown -= Time.unscaledDeltaTime;
            bool tense = chasers.Count > 0;
            if (calmSource) calmSource.volume = Mathf.MoveTowards(calmSource.volume, tense ? 0f : musicVolume, fadeSpeed * Time.unscaledDeltaTime);
            if (tenseSource) tenseSource.volume = Mathf.MoveTowards(tenseSource.volume, tense ? musicVolume : 0f, fadeSpeed * 1.5f * Time.unscaledDeltaTime);
        }
    }
}
