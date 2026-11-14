using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace QuarantineZone
{
    /// <summary>Player health, damage feedback (red vignette + sound + heartbeat) and death.</summary>
    public class PlayerHealth : MonoBehaviour
    {
        public float maxHealth = 100f;
        public Image damageVignette;
        public AudioSource sfxSource;
        public AudioSource heartbeatSource;
        public AudioClip damageClip;
        public AudioClip healClip;

        public float Health { get; private set; }
        public bool IsDead { get; private set; }

        void Awake()
        {
            Health = maxHealth;
            if (damageVignette != null) SetVignette(0f);
        }

        void Update()
        {
            if (damageVignette != null)
            {
                float low = Health < 35f ? Mathf.Lerp(0.35f, 0.15f, Health / 35f) : 0f;
                float a = Mathf.MoveTowards(damageVignette.color.a, low, Time.deltaTime * 0.8f);
                SetVignette(a);
            }
            if (heartbeatSource != null)
            {
                bool shouldBeat = !IsDead && Health < 35f;
                if (shouldBeat && !heartbeatSource.isPlaying) heartbeatSource.Play();
                if (!shouldBeat && heartbeatSource.isPlaying) heartbeatSource.Stop();
            }
        }

        void SetVignette(float a)
        {
            Color c = damageVignette.color; c.a = a; damageVignette.color = c;
        }

        public void TakeDamage(float amount)
        {
            if (IsDead) return;
            Health = Mathf.Max(0f, Health - amount);
            if (damageVignette != null) SetVignette(0.85f);
            if (sfxSource != null && damageClip != null) sfxSource.PlayOneShot(damageClip);
            if (Health <= 0f) StartCoroutine(Die());
        }

        public bool Heal(float amount)
        {
            if (IsDead || Health >= maxHealth) return false;
            Health = Mathf.Min(maxHealth, Health + amount);
            if (sfxSource != null && healClip != null) sfxSource.PlayOneShot(healClip);
            return true;
        }

        IEnumerator Die()
        {
            IsDead = true;
            var pc = GetComponent<PlayerController>();
            if (pc != null) pc.InputLocked = true;
            // fall over
            Transform cam = pc != null ? pc.cameraRoot : null;
            float t = 0f;
            while (t < 1.2f)
            {
                t += Time.deltaTime;
                if (cam != null)
                {
                    cam.localPosition = Vector3.Lerp(cam.localPosition, new Vector3(0f, 0.3f, 0f), Time.deltaTime * 3f);
                    cam.localRotation = Quaternion.Slerp(cam.localRotation, Quaternion.Euler(-20f, 0f, 70f), Time.deltaTime * 3f);
                }
                yield return null;
            }
            GameState.LastLevel = SceneManager.GetActiveScene().name;
            PlayerController.LockCursor(false);
            SceneManager.LoadScene(GameState.GameOverScene);
        }
    }
}
